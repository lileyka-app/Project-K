using MediatR;
using ProjectK.BusinessLogic.Modules.AgendaModule.Rules;
using ProjectK.BusinessLogic.Modules.AgendaModule.Services;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.NotificationsModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Events.AgendaModule;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.JournalModule;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Features.Agenda;

public sealed record DeleteAgendaItemCommand(Guid AgendaItemKey) : IRequest<ServiceResult<Unit>>;

internal sealed class DeleteAgendaItemCommandHandler : IRequestHandler<DeleteAgendaItemCommand, ServiceResult<Unit>>
{
    private readonly IUnitOfWork _uow;
    private readonly IMembershipDirectory _memberships;
    private readonly IOfficeDirectory _offices;
    private readonly IKurinDirectory _kurins;
    private readonly IKurinTagDirectory _tags;
    private readonly IAgendaAccessService _access;
    private readonly ICurrentUserContext _currentUser;
    private readonly IDomainEventPublisher _events;
    private readonly IJournalModule _audit;
    private readonly AgendaTargetNameService _targetNames;
    private readonly AgendaNotificationRecipientService _recipients;

    public DeleteAgendaItemCommandHandler(
        IUnitOfWork uow,
        IMembershipDirectory memberships,
        IOfficeDirectory offices,
        IKurinDirectory kurins,
        IKurinTagDirectory tags,
        IAgendaAccessService access,
        ICurrentUserContext currentUser,
        IDomainEventPublisher events,
        IJournalModule audit, AgendaTargetNameService targetNames, AgendaNotificationRecipientService recipients)
    {
        _uow = uow;
        _memberships = memberships;
        _offices = offices;
        _kurins = kurins;
        _tags = tags;
        _access = access;
        _currentUser = currentUser;
        _events = events;
        _audit = audit;
        _targetNames = targetNames;
        _recipients = recipients;
    }

    public async Task<ServiceResult<Unit>> Handle(DeleteAgendaItemCommand request, CancellationToken cancellationToken)
    {
        var item = await _uow.AgendaItems.GetByKeyWithAssignmentsAsync(request.AgendaItemKey, cancellationToken);
        if (item is null)
        {
            return AgendaErrors.NotFound<Unit>();
        }

        var viewer = await _access.BuildViewerAsync(item.KurinKey, cancellationToken);
        if (viewer.KurinKey != _currentUser.KurinKey)
        {
            return AgendaErrors.OtherKurin<Unit>();
        }

        if (!AgendaAccessService.CanManage(item, viewer))
        {
            return ServiceResult<Unit>.Failure(ResultType.Forbidden, AgendaErrors.AgendaDeleteForbidden, "Only the creator or leadership may delete this item.");
        }

        // Resolve who was assigned before the row (and its assignments) are gone.
        var actorUserKey = viewer.ViewerUserKey ?? Guid.Empty;
        var recipients = await _recipients.ResolveAsync(item, actorUserKey, cancellationToken);
        var title = item.Title;
        var kind = item.Kind;
        var kurinKey = item.KurinKey;

        var targets = AgendaJournalRules.TargetsOf(item);
        var names = await _targetNames.LoadAsync(kurinKey, targets, cancellationToken);
        await _audit.RecordAsync(
            new KurinJournalEntryModel(
                JournalArea.Agenda,
                JournalActionRules.Agenda.Deleted,
                item.AgendaItemKey,
                title,
                Changes: JournalChangeRules.Removed([.. AgendaJournalRules.Of(item), (AgendaJournalRules.Targets, names.Describe(targets))]),
                KurinKey: kurinKey),
            cancellationToken);

        // Assignments are removed by the cascade delete configured on the relationship.
        _uow.AgendaItems.Delete(item, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        await _events.PublishAsync(
            new AgendaItemRemoved(
                request.AgendaItemKey,
                kurinKey,
                kind,
                title,
                recipients,
                actorUserKey),
            cancellationToken);

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

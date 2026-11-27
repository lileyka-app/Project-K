using MediatR;
using ProjectK.BusinessLogic.Modules.AgendaModule.Services;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.JournalModule;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Features.Agenda;

/// <summary>
/// Puts a task into the archive or takes it back. Whoever may edit the task may do either; a task
/// taken back from the archive returns to the column it was in, with its parts as they were.
/// </summary>
public sealed record SetAgendaItemArchivedCommand(Guid AgendaItemKey, bool Archived) : IRequest<ServiceResult<Unit>>;

internal sealed class SetAgendaItemArchivedCommandHandler : IRequestHandler<SetAgendaItemArchivedCommand, ServiceResult<Unit>>
{
    private readonly IUnitOfWork _uow;
    private readonly IAgendaPermissionService _access;
    private readonly ICurrentUserContext _currentUser;
    private readonly TimeProvider _time;
    private readonly IJournalModule _audit;

    public SetAgendaItemArchivedCommandHandler(IUnitOfWork uow, IAgendaPermissionService access, ICurrentUserContext currentUser, TimeProvider time, IJournalModule audit)
    {
        _uow = uow;
        _access = access;
        _currentUser = currentUser;
        _time = time;
        _audit = audit;
    }

    public async Task<ServiceResult<Unit>> Handle(SetAgendaItemArchivedCommand request, CancellationToken cancellationToken)
    {
        var item = await _uow.AgendaItems.GetByKeyWithAssignmentsAsync(request.AgendaItemKey, cancellationToken);
        if (item is null)
        {
            return AgendaErrors.NotFound<Unit>();
        }

        if (item.Kind != AgendaItemKind.Task)
        {
            return ServiceResult<Unit>.Failure(ResultType.BadRequest, AgendaErrors.AgendaArchiveTasksOnly, "Only tasks are archived; events stay in the calendar.");
        }

        var viewer = await _access.BuildViewerAsync(item.KurinKey, cancellationToken);
        if (viewer.KurinKey != _currentUser.KurinKey)
        {
            return AgendaErrors.OtherKurin<Unit>();
        }

        if (!AgendaPermissionService.CanManage(item, viewer))
        {
            return ServiceResult<Unit>.Failure(ResultType.Forbidden, AgendaErrors.AgendaEditForbidden, "Only the creator or leadership may archive this task.");
        }

        if (request.Archived == item.ArchivedAtUtc.HasValue)
        {
            return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
        }

        var now = _time.GetUtcNow().UtcDateTime;
        item.ArchivedAtUtc = request.Archived ? now : null;
        item.ArchivedByUserKey = request.Archived ? viewer.ViewerUserKey : null;
        // Taken back, a done task would otherwise be swept into the archive again the same night.
        if (!request.Archived && item.CompletedAtUtc.HasValue)
        {
            item.CompletedAtUtc = now;
        }

        item.UpdatedDate = now;
        await _audit.RecordAsync(
            new KurinJournalEntryModel(
                JournalArea.Agenda,
                request.Archived ? JournalActionRules.Agenda.Archived : JournalActionRules.Agenda.Restored,
                item.AgendaItemKey,
                item.Title,
                KurinKey: item.KurinKey),
            cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

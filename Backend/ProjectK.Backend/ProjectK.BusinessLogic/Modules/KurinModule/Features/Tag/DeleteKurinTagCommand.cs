using MediatR;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Events.KurinModule;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.JournalModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Tag;

/// <summary>
/// Deletes a tag and takes it off everyone who carried it. One journal entry says how many: an
/// entry per person would bury the journal for a single click. Allowed with tags off too, so a kurin
/// can clear what it no longer wants.
/// </summary>
public sealed record DeleteKurinTagCommand(Guid KurinKey, Guid KurinTagKey) : IRequest<ServiceResult<Unit>>;

internal sealed class DeleteKurinTagCommandHandler : IRequestHandler<DeleteKurinTagCommand, ServiceResult<Unit>>
{
    private readonly IUnitOfWork _uow;
    private readonly IJournalModule _audit;
    private readonly IDomainEventPublisher _events;

    public DeleteKurinTagCommandHandler(IUnitOfWork uow, IJournalModule audit, IDomainEventPublisher events)
    {
        _uow = uow;
        _audit = audit;
        _events = events;
    }

    public async Task<ServiceResult<Unit>> Handle(DeleteKurinTagCommand request, CancellationToken cancellationToken)
    {
        var tag = await _uow.KurinTags.GetWithMembersAsync(request.KurinTagKey, cancellationToken);
        if (tag is null || tag.KurinKey != request.KurinKey)
        {
            return ServiceResult<Unit>.Failure(ResultType.NotFound, KurinErrors.TagNotFound, "Tag was not found in this kurin.");
        }

        await _audit.RecordAsync(
            new KurinJournalEntryModel(JournalArea.Tag, JournalActionRules.Tag.Deleted, tag.KurinTagKey, tag.Name,
                Changes: JournalChangeRules.Removed(("name", tag.Name), ("carriedBy", tag.Members.Count)),
                KurinKey: request.KurinKey),
            cancellationToken);

        // Events and tasks aimed at the tag name it by key alone; the agenda drops them on this unit of work.
        await _events.PublishAsync(new KurinTagRemoved(request.KurinKey, tag.KurinTagKey), cancellationToken);
        _uow.KurinTags.Delete(tag, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        await _events.PublishAsync(new KurinTagDeleted(request.KurinKey, tag.KurinTagKey), cancellationToken);

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

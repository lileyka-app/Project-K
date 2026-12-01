using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.BusinessLogic.Shared.Rules;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Events.KurinModule;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Rules.JournalModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Group;

/// <summary>
/// Dissolves a гурток. Nothing is erased: the гурток, its провід and that провід's history move to
/// the kurin's archive, and only the danger zone deletes them for good.
/// </summary>
public sealed record DeleteGroupCommand(Guid GroupKey) : IRequest<ServiceResult<Unit>>;

internal sealed class DeleteGroupCommandHandler(
    IUnitOfWork unitOfWork,
    IBackendCacheService cache,
    IJournalModule audit,
    TimeProvider time,
    IDuesModule dues,
    IDomainEventPublisher events)
    : IRequestHandler<DeleteGroupCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(DeleteGroupCommand request, CancellationToken cancellationToken)
    {
        if (request.GroupKey == Guid.Empty)
        {
            return ServiceResult<Unit>.Failure(
                ResultType.BadRequest,
                KurinErrors.GroupKeyEmpty,
                "GroupKey cannot be empty.");
        }
        var existing = await unitOfWork.Groups.GetByKeyAsync(request.GroupKey, cancellationToken);
        if (existing is null)
        {
            return ServiceResult<Unit>.Failure(
                ResultType.NotFound,
                KurinErrors.GroupNotFound,
                $"Group with key {request.GroupKey} not found.");
        }

        // A dissolved гурток's box is no longer read anywhere: money left in it would be stuck.
        if (!await dues.IsGroupCashBoxSettledAsync(existing.KurinKey, existing.GroupKey, cancellationToken))
        {
            return ServiceResult<Unit>.Failure(
                ResultType.Conflict,
                KurinErrors.DissolveWithDues,
                "The гурток's box still holds money, owes the kurin or has accounts in debt.");
        }

        var now = time.GetUtcNow().UtcDateTime;

        // The people stay, and stay in the kurin — they are simply no longer in a гурток. Its проводи
        // close and its впорядники lead nothing, and tasks aimed at it lose that target; the member and agenda
        // modules do that on this unit of work.
        await events.PublishAsync(new GroupDissolved(existing.KurinKey, existing.GroupKey, now), cancellationToken);

        existing.DissolvedAtUtc = now;
        await audit.RecordAsync(
            new KurinJournalEntryModel(JournalArea.Archive, JournalActionRules.Archive.GroupDissolved, existing.GroupKey, existing.Name, KurinKey: existing.KurinKey),
            cancellationToken);

        var changes = await unitOfWork.SaveChangesAsync(cancellationToken);
        if (changes <= 0)
        {
            return ServiceResult<Unit>.Failure(
                ResultType.InternalServerError,
                KurinErrors.GroupDeleteFailed,
                "Failed to delete Group due to internal error.");
        }
        cache.Invalidate(BackendCacheRules.GroupReads);
        cache.Invalidate(BackendCacheRules.MentorScopeReads);

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

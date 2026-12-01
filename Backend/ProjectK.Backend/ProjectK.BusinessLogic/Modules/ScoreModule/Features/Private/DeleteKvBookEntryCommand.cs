using ProjectK.BusinessLogic.Modules.ScoreModule.Rules;
using ProjectK.BusinessLogic.Modules.ScoreModule.Services;
using ProjectK.Common.Contracts.ScoreModule;
using ProjectK.Common.Enums.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.ScoreModule.Features.Private;

public sealed record DeleteKvBookEntryCommand(Guid KurinKey, Guid EntryKey) : IRequest<ServiceResult<Unit>>;

internal sealed class DeleteKvBookEntryCommandHandler(
    ScoreAccessService access,
    IUnitOfWork score,
    ICurrentUserContext currentUser,
    TimeProvider time,
    ScoreHistoryService trail)
    : IRequestHandler<DeleteKvBookEntryCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(DeleteKvBookEntryCommand request, CancellationToken cancellationToken)
    {
        if (await access.RefusePrivateAsync<Unit>(request.KurinKey, ResourceAction.Delete, cancellationToken) is { } refused)
        {
            return refused;
        }

        var entry = await score.KvBookEntries.GetByKeyAsync(request.EntryKey, cancellationToken);
        if (entry is null || entry.KurinKey != request.KurinKey || entry.IsDeleted)
        {
            return ScoreErrors.NotFound<Unit>("There is no such entry here.");
        }

        var now = time.GetUtcNow().UtcDateTime;
        entry.DeletedAtUtc = now;
        entry.DeletedByUserKey = currentUser.UserId;
        entry.UpdatedDate = now;
        score.KvBookEntries.Update(entry, cancellationToken);
        trail.Record(request.KurinKey, ScoreEntryRules.PrivateEntry, entry.PrivateScoreEntryKey, ScoreEntryRules.Deleted, KvBookEntryRules.Snapshot(entry), currentUser.UserId, now);

        await score.SaveChangesAsync(cancellationToken);
        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

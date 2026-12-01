using ProjectK.BusinessLogic.Modules.ScoreModule.Rules;
using ProjectK.BusinessLogic.Modules.ScoreModule.Services;
using ProjectK.Common.Contracts.ScoreModule;
using ProjectK.Common.Enums.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.ScoreModule.Features.Entry;

public sealed record DeleteScoreEntryCommand(Guid KurinKey, Guid EntryKey) : IRequest<ServiceResult<Unit>>;

internal sealed class DeleteScoreEntryCommandHandler(
    ScoreAccessService access,
    KurinScoreService books,
    IUnitOfWork score,
    ICurrentUserContext currentUser,
    TimeProvider time,
    ScoreHistoryService trail)
    : IRequestHandler<DeleteScoreEntryCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(DeleteScoreEntryCommand request, CancellationToken cancellationToken)
    {
        if (access.Refuse<Unit>(request.KurinKey) is { } refused)
        {
            return refused;
        }

        var entry = await score.ScoreEntries.GetByKeyAsync(request.EntryKey, cancellationToken);
        if (entry is null || entry.KurinKey != request.KurinKey || entry.IsDeleted)
        {
            return ScoreErrors.NotFound<Unit>("There is no such entry here.");
        }

        var book = await books.OpenAsync(request.KurinKey, cancellationToken);
        var groupKey = entry.GroupKey ?? (book.Memberships.TryGetValue(entry.MembershipKey!.Value, out var m) && m.LeftAtUtc is null ? m.GroupKey : null);
        if (!await access.MayScoreAsync(request.KurinKey, groupKey, ResourceAction.Delete, cancellationToken))
        {
            return ScoreErrors.Refused<Unit>();
        }

        var now = time.GetUtcNow().UtcDateTime;
        entry.DeletedAtUtc = now;
        entry.DeletedByUserKey = currentUser.UserId;
        entry.UpdatedDate = now;
        score.ScoreEntries.Update(entry, cancellationToken);
        trail.Record(request.KurinKey, ScoreEntryRules.Entry, entry.ScoreEntryKey, ScoreEntryRules.Deleted, ScoreEntryRules.Snapshot(entry), currentUser.UserId, now);

        await score.SaveChangesAsync(cancellationToken);
        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

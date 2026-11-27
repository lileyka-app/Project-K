using MediatR;
using ProjectK.BusinessLogic.Modules.ScoreModule.Rules;
using ProjectK.BusinessLogic.Modules.ScoreModule.Services;
using ProjectK.Common.Contracts.ScoreModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.ScoreModule.Features.Entry;

public sealed record DeleteScoreEntryCommand(Guid KurinKey, Guid EntryKey) : IRequest<ServiceResult<Unit>>;

internal sealed class DeleteScoreEntryCommandHandler : IRequestHandler<DeleteScoreEntryCommand, ServiceResult<Unit>>
{
    private readonly ScorePermissionService _access;
    private readonly KurinScoreService _books;
    private readonly IUnitOfWork _score;
    private readonly ICurrentUserContext _currentUser;
    private readonly TimeProvider _time;
    private readonly ScoreHistoryService _trail;

    public DeleteScoreEntryCommandHandler(ScorePermissionService access, KurinScoreService books, IUnitOfWork score, ICurrentUserContext currentUser, TimeProvider time, ScoreHistoryService trail)
    {
        _access = access;
        _books = books;
        _score = score;
        _currentUser = currentUser;
        _time = time;
        _trail = trail;
    }

    public async Task<ServiceResult<Unit>> Handle(DeleteScoreEntryCommand request, CancellationToken cancellationToken)
    {
        if (_access.Refuse<Unit>(request.KurinKey) is { } refused)
        {
            return refused;
        }

        var entry = await _score.ScoreEntries.GetByKeyAsync(request.EntryKey, cancellationToken);
        if (entry is null || entry.KurinKey != request.KurinKey || entry.IsDeleted)
        {
            return ScoreErrors.NotFound<Unit>("There is no such entry here.");
        }

        var book = await _books.OpenAsync(request.KurinKey, cancellationToken);
        var groupKey = entry.GroupKey ?? (book.Memberships.TryGetValue(entry.MembershipKey!.Value, out var m) && m.LeftAtUtc is null ? m.GroupKey : null);
        if (!await _access.MayScoreAsync(request.KurinKey, groupKey, ResourceAction.Delete, cancellationToken))
        {
            return ScoreErrors.Refused<Unit>();
        }

        var now = _time.GetUtcNow().UtcDateTime;
        entry.DeletedAtUtc = now;
        entry.DeletedByUserKey = _currentUser.UserId;
        entry.UpdatedDate = now;
        _score.ScoreEntries.Update(entry, cancellationToken);
        _trail.Record(request.KurinKey, ScoreHistoryRules.Entry, entry.ScoreEntryKey, ScoreHistoryRules.Deleted, ScoreEntryRules.Snapshot(entry), _currentUser.UserId, now);

        await _score.SaveChangesAsync(cancellationToken);
        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

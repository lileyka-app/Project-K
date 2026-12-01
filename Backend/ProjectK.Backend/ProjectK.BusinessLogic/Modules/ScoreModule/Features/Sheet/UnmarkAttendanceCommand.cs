using ProjectK.BusinessLogic.Modules.ScoreModule.Rules;
using ProjectK.BusinessLogic.Modules.ScoreModule.Services;
using ProjectK.Common.Contracts.ScoreModule;
using ProjectK.Common.Enums.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.ScoreModule.Features.Sheet;

/// <summary>Takes a mark off. Anyone who may score the person's гурток may, whoever put it there.</summary>
public sealed record UnmarkAttendanceCommand(Guid KurinKey, Guid AgendaItemKey, DateTime OccurrenceStartUtc, Guid MembershipKey)
    : IRequest<ServiceResult<Unit>>;

internal sealed class UnmarkAttendanceCommandHandler(
    ScoreAccessService access,
    IUnitOfWork score,
    IKurinModule memberships,
    ICurrentUserContext currentUser,
    TimeProvider time,
    ScoreHistoryService trail)
    : IRequestHandler<UnmarkAttendanceCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(UnmarkAttendanceCommand request, CancellationToken cancellationToken)
    {
        if (access.Refuse<Unit>(request.KurinKey) is { } refused)
        {
            return refused;
        }

        var mark = await score.ScoreAttendances.GetStandingAsync(
            request.MembershipKey, request.AgendaItemKey, DateTime.SpecifyKind(request.OccurrenceStartUtc, DateTimeKind.Utc), cancellationToken);
        if (mark is null || mark.KurinKey != request.KurinKey)
        {
            return ScoreErrors.NotFound<Unit>("Nobody is marked here.");
        }

        var membership = (await memberships.GetInKurinAsync(request.KurinKey, cancellationToken))
            .FirstOrDefault(m => m.MembershipKey == request.MembershipKey);
        if (!await access.MayScoreAsync(request.KurinKey, membership?.LeftAtUtc is null ? membership?.GroupKey : null, ResourceAction.Delete, cancellationToken))
        {
            return ScoreErrors.Refused<Unit>();
        }

        var now = time.GetUtcNow().UtcDateTime;
        mark.RemovedAtUtc = now;
        mark.RemovedByUserKey = currentUser.UserId;
        mark.UpdatedDate = now;
        score.ScoreAttendances.Update(mark, cancellationToken);
        trail.Record(request.KurinKey, ScoreEntryRules.Attendance, mark.ScoreAttendanceKey, ScoreEntryRules.Deleted,
            MarkAttendanceCommandHandler.Snapshot(mark), currentUser.UserId, now);

        await score.SaveChangesAsync(cancellationToken);
        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

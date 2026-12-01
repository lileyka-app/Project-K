using FluentValidation;
using ProjectK.BusinessLogic.Modules.ScoreModule.Models;
using ProjectK.BusinessLogic.Modules.ScoreModule.Rules;
using ProjectK.BusinessLogic.Modules.ScoreModule.Services;
using ProjectK.Common.Contracts.AgendaModule;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Contracts.ScoreModule;
using ProjectK.Common.Dtos.ScoreModule;
using ProjectK.Common.Entities.ScoreModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Exceptions;
using ProjectK.Common.Models.KurinModule;

namespace ProjectK.BusinessLogic.Modules.ScoreModule.Features.Sheet;

/// <summary>
/// Marks people present at one occurrence. Someone already marked stays marked by whoever did it
/// first — the result says so, and the unique index says so again for two судді who click at once.
/// The first mark takes back «did not take place», if someone said it of this occurrence.
/// </summary>
public sealed record MarkAttendanceCommand(Guid KurinKey, Guid AgendaItemKey, DateTime OccurrenceStartUtc, MarkAttendanceRequest Request)
    : IRequest<ServiceResult<IReadOnlyList<MarkAttendanceResultDto>>>;

internal sealed class MarkAttendanceCommandValidator : AbstractValidator<MarkAttendanceCommand>
{
    public MarkAttendanceCommandValidator()
    {
        RuleFor(c => c.KurinKey).NotEmpty();
        RuleFor(c => c.AgendaItemKey).NotEmpty();
        RuleFor(c => c.Request.MembershipKeys).NotEmpty().Must(keys => keys.Count <= 500);
    }
}

internal sealed class MarkAttendanceCommandHandler(
    ScoreAccessService access,
    IUnitOfWork score,
    IAgendaModule agenda,
    IKurinModule memberships,
    KurinScoreService books,
    ICurrentUserContext currentUser,
    TimeProvider time,
    IKraiModule profiles,
    IJournalModule audit,
    ScoreHistoryService trail)
    : IRequestHandler<MarkAttendanceCommand, ServiceResult<IReadOnlyList<MarkAttendanceResultDto>>>
{
    public async Task<ServiceResult<IReadOnlyList<MarkAttendanceResultDto>>> Handle(MarkAttendanceCommand request, CancellationToken cancellationToken)
    {
        if (access.Refuse<IReadOnlyList<MarkAttendanceResultDto>>(request.KurinKey) is { } refused)
        {
            return refused;
        }

        var occurrence = await EventOccurrenceModel.LoadAsync(agenda, profiles, request.KurinKey, request.AgendaItemKey, request.OccurrenceStartUtc, cancellationToken);
        if (occurrence is null)
        {
            return ScoreErrors.NotFound<IReadOnlyList<MarkAttendanceResultDto>>("There is no such event, or it does not meet that day.");
        }

        var youths = (await memberships.GetInKurinAsync(request.KurinKey, cancellationToken))
            .Where(m => m.Kind == MembershipKind.Youth && m.LeftAtUtc is null)
            .ToDictionary(m => m.MembershipKey);

        try
        {
            return await MarkAsync(request, occurrence, youths, cancellationToken);
        }
        catch (DuplicateRowException)
        {
            // Another judge marked one of these people between our check and our save. A second
            // pass sees their mark and answers AlreadyMarked for that person, and marks the rest.
            return await MarkAsync(request, occurrence, youths, cancellationToken);
        }
    }

    private async Task<ServiceResult<IReadOnlyList<MarkAttendanceResultDto>>> MarkAsync(
        MarkAttendanceCommand request,
        EventOccurrenceModel occurrence,
        IReadOnlyDictionary<Guid, KurinMembershipModel> youths,
        CancellationToken cancellationToken)
    {
        var occurrenceStartUtc = occurrence.StartUtc;
        var results = new List<MarkAttendanceResultDto>();
        var now = time.GetUtcNow().UtcDateTime;
        KurinScoreModel? book = null;

        foreach (var membershipKey in request.Request.MembershipKeys.Distinct())
        {
            if (!youths.TryGetValue(membershipKey, out var membership))
            {
                return ScoreErrors.NotFound<IReadOnlyList<MarkAttendanceResultDto>>("That person is not a youth of this kurin.");
            }

            if (!await access.MayScoreAsync(request.KurinKey, membership.GroupKey, ResourceAction.Create, cancellationToken))
            {
                return ScoreErrors.Refused<IReadOnlyList<MarkAttendanceResultDto>>();
            }

            var standing = await score.ScoreAttendances.GetStandingAsync(membershipKey, request.AgendaItemKey, occurrenceStartUtc, cancellationToken);
            if (standing is not null)
            {
                book ??= await books.OpenAsync(request.KurinKey, cancellationToken);
                results.Add(new MarkAttendanceResultDto { MembershipKey = membershipKey, Outcome = "AlreadyMarked", MarkedByName = book.NameOfAccount(standing.MarkedByUserKey) });
                continue;
            }

            var mark = new ScoreAttendance
            {
                KurinKey = request.KurinKey,
                MembershipKey = membershipKey,
                AgendaItemKey = request.AgendaItemKey,
                OccurrenceStartUtc = occurrenceStartUtc,
                MarkedByUserKey = currentUser.UserId,
                MarkedAtUtc = now,
                CreatedDate = now,
                UpdatedDate = now
            };
            score.ScoreAttendances.Create(mark, cancellationToken);
            trail.Record(request.KurinKey, ScoreEntryRules.Attendance, mark.ScoreAttendanceKey, ScoreEntryRules.Created, Snapshot(mark), currentUser.UserId, now);
            results.Add(new MarkAttendanceResultDto { MembershipKey = membershipKey, Outcome = "Marked", MarkedByName = null });
        }

        // A meeting someone was at took place, whatever was said of it before.
        if (results.Any(r => r.Outcome == "Marked")
            && await score.ScoreNotHeldOccurrences.FindAsync(request.AgendaItemKey, occurrenceStartUtc, cancellationToken) is { } notHeld)
        {
            score.ScoreNotHeldOccurrences.Delete(notHeld, cancellationToken);
            await SetOccurrenceNotHeldCommandHandler.RecordAsync(audit, request.KurinKey, occurrence, notHeld: false, cancellationToken);
        }

        await score.SaveChangesAsync(cancellationToken);
        return new ServiceResult<IReadOnlyList<MarkAttendanceResultDto>>(ResultType.Success, results);
    }

    internal static object Snapshot(ScoreAttendance mark) => new
    {
        mark.MembershipKey,
        mark.AgendaItemKey,
        mark.OccurrenceStartUtc,
        mark.MarkedByUserKey,
        mark.MarkedAtUtc,
        mark.RemovedAtUtc,
        mark.RemovedByUserKey
    };
}

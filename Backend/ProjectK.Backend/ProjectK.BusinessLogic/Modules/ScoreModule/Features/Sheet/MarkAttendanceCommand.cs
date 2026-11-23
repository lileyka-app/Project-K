using FluentValidation;
using MediatR;
using ProjectK.BusinessLogic.Modules.ScoreModule.Models;
using ProjectK.BusinessLogic.Modules.ScoreModule.Rules;
using ProjectK.BusinessLogic.Modules.ScoreModule.Services;
using ProjectK.Common.Contracts.AgendaModule;
using ProjectK.Common.Contracts.AuditModule;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.ScoreModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.ScoreModule;
using ProjectK.Common.Dtos.ScoreModule.Requests;
using ProjectK.Common.Entities.ScoreModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Exceptions;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Models.Shared;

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

internal sealed class MarkAttendanceCommandHandler : IRequestHandler<MarkAttendanceCommand, ServiceResult<IReadOnlyList<MarkAttendanceResultDto>>>
{
    private readonly ScoreAccessService _access;
    private readonly IUnitOfWork _score;
    private readonly IAgendaDirectory _agenda;
    private readonly IMembershipDirectory _memberships;
    private readonly ScoreBookService _books;
    private readonly ICurrentUserContext _currentUser;
    private readonly TimeProvider _time;
    private readonly IKraiProfileDirectory _profiles;
    private readonly IKurinAudit _audit;
    private readonly ScoreTrailService _trail;

    public MarkAttendanceCommandHandler(
        ScoreAccessService access,
        IUnitOfWork score,
        IAgendaDirectory agenda,
        IMembershipDirectory memberships,
        ScoreBookService books,
        ICurrentUserContext currentUser,
        TimeProvider time,
        IKraiProfileDirectory profiles,
        IKurinAudit audit, ScoreTrailService trail)
    {
        _access = access;
        _score = score;
        _agenda = agenda;
        _memberships = memberships;
        _books = books;
        _currentUser = currentUser;
        _time = time;
        _profiles = profiles;
        _audit = audit;
        _trail = trail;
    }

    public async Task<ServiceResult<IReadOnlyList<MarkAttendanceResultDto>>> Handle(MarkAttendanceCommand request, CancellationToken cancellationToken)
    {
        if (_access.Refuse<IReadOnlyList<MarkAttendanceResultDto>>(request.KurinKey) is { } refused)
        {
            return refused;
        }

        var occurrence = await EventOccurrenceModel.LoadAsync(_agenda, _profiles, request.KurinKey, request.AgendaItemKey, request.OccurrenceStartUtc, cancellationToken);
        if (occurrence is null)
        {
            return ScoreErrors.NotFound<IReadOnlyList<MarkAttendanceResultDto>>("There is no such event, or it does not meet that day.");
        }

        var youths = (await _memberships.GetInKurinAsync(request.KurinKey, cancellationToken))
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
        var now = _time.GetUtcNow().UtcDateTime;
        ScoreBookModel? book = null;

        foreach (var membershipKey in request.Request.MembershipKeys.Distinct())
        {
            if (!youths.TryGetValue(membershipKey, out var membership))
            {
                return ScoreErrors.NotFound<IReadOnlyList<MarkAttendanceResultDto>>("That person is not a youth of this kurin.");
            }

            if (!await _access.MayScoreAsync(request.KurinKey, membership.GroupKey, ResourceAction.Create, cancellationToken))
            {
                return ScoreErrors.Refused<IReadOnlyList<MarkAttendanceResultDto>>();
            }

            var standing = await _score.ScoreAttendances.GetStandingAsync(membershipKey, request.AgendaItemKey, occurrenceStartUtc, cancellationToken);
            if (standing is not null)
            {
                book ??= await _books.OpenAsync(request.KurinKey, cancellationToken);
                results.Add(new MarkAttendanceResultDto { MembershipKey = membershipKey, Outcome = "AlreadyMarked", MarkedByName = book.NameOfAccount(standing.MarkedByUserKey) });
                continue;
            }

            var mark = new ScoreAttendance
            {
                KurinKey = request.KurinKey,
                MembershipKey = membershipKey,
                AgendaItemKey = request.AgendaItemKey,
                OccurrenceStartUtc = occurrenceStartUtc,
                MarkedByUserKey = _currentUser.UserId,
                MarkedAtUtc = now,
                CreatedDate = now,
                UpdatedDate = now
            };
            _score.ScoreAttendances.Create(mark, cancellationToken);
            _trail.Record(request.KurinKey, ScoreTrailRules.Attendance, mark.ScoreAttendanceKey, ScoreTrailRules.Created, Snapshot(mark), _currentUser.UserId, now);
            results.Add(new MarkAttendanceResultDto { MembershipKey = membershipKey, Outcome = "Marked", MarkedByName = null });
        }

        // A meeting someone was at took place, whatever was said of it before.
        if (results.Any(r => r.Outcome == "Marked")
            && await _score.ScoreNotHeldOccurrences.FindAsync(request.AgendaItemKey, occurrenceStartUtc, cancellationToken) is { } notHeld)
        {
            _score.ScoreNotHeldOccurrences.Delete(notHeld, cancellationToken);
            await SetOccurrenceNotHeldCommandHandler.RecordAsync(_audit, request.KurinKey, occurrence, notHeld: false, cancellationToken);
        }

        await _score.SaveChangesAsync(cancellationToken);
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

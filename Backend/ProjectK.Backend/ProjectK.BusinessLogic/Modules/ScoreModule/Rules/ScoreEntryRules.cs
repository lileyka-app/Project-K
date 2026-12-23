using FluentValidation;
using ProjectK.BusinessLogic.Modules.ScoreModule.Models;
using ProjectK.BusinessLogic.Modules.ScoreModule.Services;
using ProjectK.Common.Contracts.AgendaModule;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Dtos.ScoreModule;
using ProjectK.Common.Entities.ScoreModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.KurinModule;

namespace ProjectK.BusinessLogic.Modules.ScoreModule.Rules;

/// <summary>
/// The checks a new and an edited entry share, with the book open.
/// <para>
/// The words a score trail event is stored with: what changed (<c>Subject</c>) and how
/// (<c>Action</c>). Saved in the database as they are, so a value never changes.
/// </para>
/// </summary>
internal static class ScoreEntryRules
{
    /// <summary>
    /// Who may say an occurrence did not take place, or take that back: whoever marks everyone it was
    /// for. A kurin-wide event takes someone who marks the whole kurin (<paramref name="marks"/> with
    /// null), a гурток's someone who marks each of its гуртки; one aimed only at people or tags, anyone
    /// who marks here at all — the caller's own gate.
    /// </summary>
    public static bool MaySayNotHeld(bool aimedAtKurin, IReadOnlyCollection<Guid> groupKeys, Func<Guid?, bool> marks) =>
        aimedAtKurin ? marks(null) : groupKeys.All(key => marks(key));

    /// <summary>
    /// The shape of points given by hand: one target, a position or a free amount with a reason, and an
    /// occurrence whenever an event is named. The day may not be in the future.
    /// </summary>
    public static void AddShapeRules(AbstractValidator<UpsertScoreEntryRequest> rules, TimeProvider time)
    {
        rules.RuleFor(r => r).Must(r => r.MembershipKey.HasValue != r.GroupKey.HasValue)
            .WithMessage("Points go to a person or to a гурток — one of the two.");
        rules.RuleFor(r => r).Must(r => r.ScoreItemKey.HasValue || (r.Points.HasValue && !string.IsNullOrWhiteSpace(r.Reason)))
            .WithMessage("Pick a position from the list, or give an amount and a reason.");
        rules.RuleFor(r => r.Points).NotEqual(0).When(r => r.Points.HasValue).WithMessage("Zero points change nothing.");
        rules.RuleFor(r => r.Points).InclusiveBetween(-1000, 1000).When(r => r.Points.HasValue);
        rules.RuleFor(r => r.Reason).MaximumLength(500);
        rules.RuleFor(r => r.OccurrenceStartUtc).NotNull().When(r => r.AgendaItemKey.HasValue)
            .WithMessage("An event is named by its occurrence too.");
        rules.RuleFor(r => r.OccurredOn).LessThanOrEqualTo(_ => DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime).AddDays(1))
            .WithMessage("Points are not given ahead of the day.");
    }

    /// <summary>Null when the entry may be written as asked; otherwise why not.</summary>
    public static async Task<ServiceResult<T>?> CheckAsync<T>(
        ScoreAccessService access,
        IAgendaModule agenda,
        IKraiModule profiles,
        KurinScoreModel book,
        UpsertScoreEntryRequest request,
        Guid? editingKey,
        CancellationToken cancellationToken)
    {
        if (ResolveGroup<T>(book, request, out var groupKey) is { } unknownTarget)
        {
            return unknownTarget;
        }

        if (!await access.MayScoreAsync(book.KurinKey, groupKey, ResourceAction.Create, cancellationToken))
        {
            return ScoreErrors.Refused<T>();
        }

        if (request.ScoreItemKey is { } itemKey && book.Items.All(i => i.ScoreItemKey != itemKey || i.IsArchived))
        {
            return ScoreErrors.NotFound<T>("There is no such position on the list.");
        }

        if (request.AgendaItemKey is { } eventKey)
        {
            var occurrence = await EventOccurrenceModel.LoadAsync(agenda, profiles, book.KurinKey, eventKey, request.OccurrenceStartUtc!.Value, cancellationToken);
            if (occurrence is null)
            {
                return ScoreErrors.NotFound<T>("There is no such event, or it does not meet that day.");
            }

            if (request.ScoreItemKey is { } positionKey)
            {
                return AlreadyGiven<T>(book, request, editingKey, positionKey, eventKey, occurrence.StartUtc);
            }
        }

        return null;
    }

    private static ServiceResult<T>? ResolveGroup<T>(KurinScoreModel book, UpsertScoreEntryRequest request, out Guid? groupKey)
    {
        groupKey = null;
        if (request.MembershipKey is { } membershipKey)
        {
            if (!book.Memberships.TryGetValue(membershipKey, out var membership) || membership.Kind != MembershipKind.Youth)
            {
                return ScoreErrors.NotFound<T>("That person is not a youth of this kurin.");
            }

            groupKey = membership.LeftAtUtc is null ? membership.GroupKey : null;
        }
        else
        {
            groupKey = request.GroupKey;
            if (!book.GroupNames.ContainsKey(groupKey!.Value))
            {
                return ScoreErrors.NotFound<T>("There is no such гурток here.");
            }
        }

        return null;
    }

    private static ServiceResult<T>? AlreadyGiven<T>(KurinScoreModel book, UpsertScoreEntryRequest request, Guid? editingKey, Guid positionKey, Guid eventKey, DateTime occurrenceStartUtc)
    {
        var already = book.Entries.FirstOrDefault(e =>
            e.ScoreEntryKey != editingKey
            && e.ScoreItemKey == positionKey
            && e.AgendaItemKey == eventKey
            && e.OccurrenceStartUtc == occurrenceStartUtc
            && e.MembershipKey == request.MembershipKey
            && e.GroupKey == request.GroupKey);
        if (already is not null)
        {
            return ServiceResult.Conflict(ScoreErrors.ItemAlreadyGiven,
                $"Already given by {book.NameOfAccount(already.CreatedByUserKey) ?? "someone"}.");
        }

        return null;
    }

    /// <summary>
    /// The same position was given for the same event between our check and our save — the unique
    /// index caught what the check could not. Said the way the check would have said it.
    /// </summary>
    public static ServiceResult.Failure GivenMeanwhile() =>
        ServiceResult.Conflict(ScoreErrors.ItemAlreadyGiven, "Someone else has just given it.");

    public static void Apply(ScoreEntry entry, UpsertScoreEntryRequest request, KurinScoreModel book)
    {
        entry.ScoreItemKey = request.ScoreItemKey;
        entry.Points = request.ScoreItemKey is { } itemKey
            ? book.Items.First(i => i.ScoreItemKey == itemKey).Points
            : request.Points!.Value;
        entry.Reason = request.ScoreItemKey.HasValue ? null : request.Reason!.Trim();
        entry.AgendaItemKey = request.AgendaItemKey;
        entry.OccurrenceStartUtc = request.AgendaItemKey.HasValue ? DateTime.SpecifyKind(request.OccurrenceStartUtc!.Value, DateTimeKind.Utc) : null;
        entry.OccurredOn = request.OccurredOn;
    }

    public static object Snapshot(ScoreEntry e) => new
    {
        e.MembershipKey,
        e.GroupKey,
        e.ScoreItemKey,
        e.Points,
        e.Reason,
        e.AgendaItemKey,
        e.OccurrenceStartUtc,
        e.OccurredOn,
        e.DeletedAtUtc,
        e.DeletedByUserKey
    };

    public const string Created = "Created";
    public const string Updated = "Updated";
    public const string Deleted = "Deleted";

    public const string Attendance = "Attendance";
    public const string Entry = "Entry";
    public const string Rule = "Rule";
    public const string AttendanceRate = "AttendanceRate";
    public const string Item = "Item";
    public const string Stage = "Stage";
    public const string Settings = "Settings";
    public const string PrivateEntry = "PrivateEntry";
    public const string PrivateCriterion = "PrivateCriterion";
}

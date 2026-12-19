using ProjectK.Common.Enums.Shared;

namespace ProjectK.Common.Entities.MemberModule;

public class PlastLevelHistory
{
    public Guid PlastLevelHistoryKey { get; set; }

    public Guid MemberKey { get; set; }

    /// <summary>
    /// Where the level was reached. Nullable because entries recorded before memberships existed
    /// carry no such context — the level is the person's either way.
    /// </summary>
    public Guid? KurinKey { get; set; }
    public Member Member { get; set; } = null!;

    public PlastLevel PlastLevel { get; set; }

    /// <summary>
    /// A пластунка's ступінь rather than a пластун's: the same step, its own name and відзнака in the
    /// catalogue. A copy of <see cref="Member.IsPlastunka"/>, kept in step on every write of the member.
    /// </summary>
    public bool IsPlastunka { get; set; }

    public DateOnly DateAchieved { get; set; }

    /// <summary>
    /// A senior ступінь a юнак entered on their own card — the step out of УПЮ — waiting for the
    /// Звʼязковий of a kurin they stand in. Until confirmed it counts for nothing — not the улад, not the highest ступінь, not
    /// <see cref="Member.LatestPlastLevel"/> — and the card shows it marked as waiting.
    /// </summary>
    public bool AwaitsConfirmation { get; set; }

    /// <summary>Who confirmed a ступінь that waited; null for one that never waited.</summary>
    public Guid? ConfirmedByUserKey { get; set; }

    /// <summary>When a ступінь that waited was confirmed; null for one that never waited.</summary>
    public DateTime? ConfirmedAtUtc { get; set; }
}

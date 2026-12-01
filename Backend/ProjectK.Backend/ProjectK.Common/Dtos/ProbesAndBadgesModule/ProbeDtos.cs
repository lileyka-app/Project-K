using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.ProbesAndBadgesModule;

namespace ProjectK.Common.Dtos.ProbesAndBadgesModule;

/// <summary>What the probes and badges module knows about one person.</summary>
public sealed record MemberProgressDto(
    IReadOnlyCollection<ProbeProgressSummaryDto> Probes,
    IReadOnlyCollection<BadgeProgressSummaryDto> Badges)
{
    public static MemberProgressDto Empty { get; } = new([], []);

    public int Count => Probes.Count + Badges.Count;
}

public sealed record MyProbeDto
{
    public required string ProbeId { get; init; }
    public required string Title { get; init; }
    public required ProbeProgressStatus Status { get; init; }
    public required int SignedPoints { get; init; }
    public required int TotalPoints { get; init; }
    /// <summary>The next few points still to be signed, in the order of the проба.</summary>
    public required IReadOnlyList<MyProbePointDto> NextPoints { get; init; }
}

public sealed record MyProbePointDto
{
    public required string PointId { get; init; }
    public required string SectionCode { get; init; }
    public required string Title { get; init; }
}

public sealed record ProbePointDto(string Id, string Title);

public sealed record ProbePointProgressDto(
    Guid? ProbePointProgressKey,
    string PointId,
    bool IsSigned,
    DateTime? SignedAtUtc,
    Guid? SignedByUserKey,
    string? SignedByName,
    string? SignedByRole);

/// <summary>A проба as a person walks it: its status, who completed and verified it, its history and its points.</summary>
/// <remarks><see cref="ProbeProgressKey"/> is null for a проба not started yet.</remarks>
public sealed record ProbeProgressDto
{
    public required Guid? ProbeProgressKey { get; init; }
    public required Guid MemberKey { get; init; }
    public required Guid KurinKey { get; init; }
    public required string ProbeId { get; init; }
    public required ProbeProgressStatus Status { get; init; }
    public required DateTime? CompletedAtUtc { get; init; }
    public required Guid? CompletedByUserKey { get; init; }
    public required string? CompletedByName { get; init; }
    public required string? CompletedByRole { get; init; }
    public required DateTime? VerifiedAtUtc { get; init; }
    public required Guid? VerifiedByUserKey { get; init; }
    public required string? VerifiedByName { get; init; }
    public required string? VerifiedByRole { get; init; }
    public required IReadOnlyCollection<ProbeProgressHistoryDto> AuditTrail { get; init; }
    public required IReadOnlyCollection<ProbePointProgressDto> PointSignatures { get; init; }
}

public sealed record ProbeProgressHistoryDto(
    Guid ProbeProgressAuditEventKey,
    ProbeProgressStatus? FromStatus,
    ProbeProgressStatus ToStatus,
    string Action,
    Guid? ActorUserKey,
    string? ActorName,
    string ActorRole,
    DateTime OccurredAtUtc,
    string? Note);

/// <summary>One probe, as far as a person has taken it.</summary>
public sealed record ProbeProgressSummaryDto(
    string ProbeId,
    ProbeProgressStatus Status,
    Guid KurinKey,
    DateTime? CompletedAtUtc,
    DateTime? VerifiedAtUtc);

public sealed record ProbeSectionDto(string Id, string Code, string Title, IReadOnlyList<ProbePointDto> Points);

/// <summary>
/// A проба from the catalogue, without its points. <see cref="Edition"/> is the edition of the
/// programme, null for the one every kurin has walked since before editions were named;
/// <see cref="Order"/> is the probe's place in it; <see cref="StatusCode"/> is "approved" or "trial".
/// </summary>
public sealed record ProbeSummaryDto(
    string Id,
    string Title,
    int PointsCount,
    int SectionsCount,
    string? Edition,
    int Order,
    string KraiCode,
    string StatusCode);

public class UpdateProbePointSignatureRequest
{
    public string? Note { get; set; }
}

public class UpdateProbeProgressStatusRequest
{
    public ProbeProgressStatus Status { get; set; }
    public string? Note { get; set; }
}

/// <summary>
/// The youth programme as it stands for the person: the проба they are on and their вмілості. Only
/// for someone whose own branch is УПЮ; for anyone else <see cref="HasYouthProgram"/> is false and
/// the rest is empty, so the dashboard shows nothing of it.
/// </summary>
public sealed record MyGrowthDto
{
    public required Guid MemberKey { get; init; }
    public required bool HasYouthProgram { get; init; }

    /// <summary>The person's улад across the kurins they stand in, from their confirmed ступені (<c>UladRules</c>).</summary>
    public required Ulad Ulad { get; init; }

    /// <summary>Whether the person is 18 or older today; false without a date of birth.</summary>
    public required bool IsAdult { get; init; }

    /// <summary>The проба in hand, or the next one to start; null once every проба is verified.</summary>
    public required MyProbeDto? Probe { get; init; }
    public required MyBadgesDto Badges { get; init; }
}

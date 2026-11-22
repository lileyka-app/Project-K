namespace ProjectK.Common.Dtos.ProbesAndBadgesModule;

/// <summary>What the probes and badges module knows about one person.</summary>
public sealed record MemberProgressDto(
    IReadOnlyCollection<ProbeProgressSummaryDto> Probes,
    IReadOnlyCollection<BadgeProgressSummaryDto> Badges)
{
    public static MemberProgressDto Empty { get; } = new([], []);

    public int Count => Probes.Count + Badges.Count;
}

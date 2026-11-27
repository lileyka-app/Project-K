using ProjectK.Common.Dtos.ProbesAndBadgesModule;

namespace ProjectK.Common.Rules.ProbesAndBadgesModule;

/// <summary>
/// What the kurin's journal calls a проба, its point or a вмілість: the catalogue's title at the
/// time, or the id when the catalogue does not know it. A snapshot, so the entry still reads the
/// same after the catalogue changes. The caller looks the item up in the catalogue and passes it in.
/// </summary>
public static class ProgressJournalRules
{
    /// <summary>The проба's title.</summary>
    public static string Probe(GroupedProbeDto? probe, string probeId) =>
        probe?.Title is { Length: > 0 } title ? title : probeId;

    /// <summary>The point's title within its проба.</summary>
    public static string ProbePoint(GroupedProbeDto? probe, string pointId)
    {
        var point = probe?.Sections
            .SelectMany(section => section.Points)
            .FirstOrDefault(candidate => string.Equals(candidate.Id, pointId, StringComparison.OrdinalIgnoreCase));

        return point?.Title is { Length: > 0 } title ? title : pointId;
    }

    /// <summary>The вмілість's title.</summary>
    public static string Badge(BadgeDto? badge, string badgeId) =>
        badge?.Title is { Length: > 0 } title ? title : badgeId;
}

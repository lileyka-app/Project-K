namespace ProjectK.Common.Models.ProbesAndBadgesModule;

/// <summary>
/// What the probes and вмілості module knows was earned in one kurin — the facts точкування
/// prices. Read whole, kurin by kurin, so the score needs one call and not one per person.
/// </summary>
public sealed record KurinProgressFactsModel(
    IReadOnlyCollection<BadgeConfirmedModel> Badges,
    IReadOnlyCollection<ProbePointSignedModel> ProbePoints,
    IReadOnlyCollection<ProbeClosedModel> Probes)
{
    public static KurinProgressFactsModel Empty { get; } = new([], [], []);
}

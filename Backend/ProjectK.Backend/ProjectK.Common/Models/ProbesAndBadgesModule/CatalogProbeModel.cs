namespace ProjectK.Common.Models.ProbesAndBadgesModule;

/// <summary>
/// A probe as the catalogue describes it, reduced to what somebody writing progress rows needs:
/// which probe, and which points it has, in the order the catalogue lists them.
/// </summary>
public sealed record CatalogProbeModel(string Id, string Title, IReadOnlyList<string> PointIds);

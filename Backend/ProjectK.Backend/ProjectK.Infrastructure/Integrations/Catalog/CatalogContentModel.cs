using System.Text.Json.Serialization;

namespace ProjectK.Infrastructure.Integrations.Catalog;

// The public catalogue document, schema version 2 (GET /v1/catalog). Only the fields Lilejka reads.

internal sealed record CatalogContentModel(
    [property: JsonPropertyName("schemaVersion")] int SchemaVersion,
    [property: JsonPropertyName("revision")] long Revision,
    [property: JsonPropertyName("categories")] IReadOnlyList<CatalogCategoryModel>? Categories,
    [property: JsonPropertyName("badges")] IReadOnlyList<CatalogBadgeModel>? Badges,
    [property: JsonPropertyName("probes")] IReadOnlyList<CatalogProbeContentModel>? Probes,
    [property: JsonPropertyName("awards")] IReadOnlyList<CatalogAwardModel>? Awards)
{
    [JsonPropertyName("editions")] public IReadOnlyList<CatalogEditionModel>? Editions { get; init; }
    [JsonPropertyName("degrees")] public IReadOnlyList<CatalogPlastLevelModel>? PlastLevels { get; init; }
}

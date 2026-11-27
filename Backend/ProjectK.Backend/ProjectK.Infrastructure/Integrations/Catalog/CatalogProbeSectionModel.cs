using System.Text.Json.Serialization;

namespace ProjectK.Infrastructure.Integrations.Catalog;

internal sealed record CatalogProbeSectionModel(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("points")] IReadOnlyList<CatalogRequirementModel>? Points);

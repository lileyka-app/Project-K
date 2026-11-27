using System.Text.Json.Serialization;

namespace ProjectK.Infrastructure.Integrations.Catalog;

internal sealed record CatalogProbeContentModel(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("order")] int Order,
    [property: JsonPropertyName("sections")] IReadOnlyList<CatalogProbeSectionModel>? Sections,
    [property: JsonPropertyName("points")] IReadOnlyList<CatalogRequirementModel>? Points)
{
    [JsonPropertyName("krai")] public string? Krai { get; init; }
    [JsonPropertyName("edition")] public string? Edition { get; init; }
    [JsonPropertyName("status")] public string? Status { get; init; }
}

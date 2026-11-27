using System.Text.Json.Serialization;

namespace ProjectK.Infrastructure.Integrations.Catalog;

internal sealed record CatalogRequirementModel(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("text")] string Text);

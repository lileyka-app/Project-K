using System.Text.Json.Serialization;

namespace ProjectK.Infrastructure.Integrations.Catalog;

internal sealed record CatalogCategory(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("title")] string Title);

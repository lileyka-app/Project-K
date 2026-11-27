using System.Text.Json.Serialization;

namespace ProjectK.Infrastructure.Integrations.Catalog;

/// <summary>An edition of the probes and the name the catalogue gives it for people.</summary>
internal sealed record CatalogEditionModel(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("title")] string Title);

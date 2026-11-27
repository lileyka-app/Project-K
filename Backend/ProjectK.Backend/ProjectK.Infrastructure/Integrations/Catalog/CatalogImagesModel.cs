using System.Text.Json.Serialization;

namespace ProjectK.Infrastructure.Integrations.Catalog;

internal sealed record CatalogImagesModel(
    [property: JsonPropertyName("color")] string? Color,
    [property: JsonPropertyName("bw")] string? Bw);

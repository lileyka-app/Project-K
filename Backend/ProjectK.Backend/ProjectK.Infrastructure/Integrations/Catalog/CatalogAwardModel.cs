using System.Text.Json.Serialization;

namespace ProjectK.Infrastructure.Integrations.Catalog;

internal sealed record CatalogAwardModel(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("group")] string Group,
    [property: JsonPropertyName("level")] int? Level,
    [property: JsonPropertyName("images")] CatalogImagesModel? Images)
{
    [JsonPropertyName("title")] public string? Title { get; init; }
    [JsonPropertyName("ulad")] public string? Ulad { get; init; }
}

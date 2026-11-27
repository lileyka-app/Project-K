using System.Text.Json.Serialization;

namespace ProjectK.Infrastructure.Integrations.Catalog;

/// <summary>A ступінь: one per улад and gender, in the order they are taken.</summary>
internal sealed record CatalogPlastLevel(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("ulad")] string? Ulad,
    [property: JsonPropertyName("order")] int Order,
    [property: JsonPropertyName("images")] CatalogImages? Images);

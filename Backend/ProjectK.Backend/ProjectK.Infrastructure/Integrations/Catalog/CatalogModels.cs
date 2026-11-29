using System.Text.Json.Serialization;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Models.ProbesAndBadgesModule;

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

internal sealed record CatalogBadgeModel(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("level")] int? Level,
    [property: JsonPropertyName("categories")] IReadOnlyList<string>? Categories,
    [property: JsonPropertyName("ulady")] IReadOnlyList<string>? Ulady,
    [property: JsonPropertyName("krai")] string? Krai,
    [property: JsonPropertyName("status")] string? Status,
    [property: JsonPropertyName("images")] CatalogImagesModel? Images,
    [property: JsonPropertyName("requirements")] IReadOnlyList<CatalogRequirementModel>? Requirements,
    [property: JsonPropertyName("instructorRequirements")] string? InstructorRequirements,
    [property: JsonPropertyName("author")] string? Author,
    [property: JsonPropertyName("updatedOn")] string? UpdatedOn);

internal sealed record CatalogCategoryModel(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("title")] string Title);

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

/// <summary>An edition of the probes and the name the catalogue gives it for people.</summary>
internal sealed record CatalogEditionModel(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("title")] string Title);

internal sealed record CatalogImagesModel(
    [property: JsonPropertyName("color")] string? Color,
    [property: JsonPropertyName("bw")] string? Bw);

/// <summary>A ступінь: one per улад and gender, in the order they are taken.</summary>
internal sealed record CatalogPlastLevelModel(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("ulad")] string? Ulad,
    [property: JsonPropertyName("order")] int Order,
    [property: JsonPropertyName("images")] CatalogImagesModel? Images);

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

internal sealed record CatalogProbeSectionModel(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("points")] IReadOnlyList<CatalogRequirementModel>? Points);

internal sealed record CatalogRequirementModel(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("text")] string Text);

/// <summary>One fetched catalogue, ready to read. Replaced whole, never edited.</summary>
internal sealed class CatalogStateModel
{
    public static readonly CatalogStateModel Empty = new(
        0,
        new BadgesMetadataDto(string.Empty, string.Empty, string.Empty, null, string.Empty, false, string.Empty, 0),
        [],
        [],
        new Dictionary<int, CatalogImagesModel>());

    public CatalogStateModel(
        long revision,
        BadgesMetadataDto metadata,
        IReadOnlyList<BadgeDto> badges,
        IReadOnlyList<ProbeModel> probes,
        IReadOnlyDictionary<int, CatalogImagesModel> awardImages)
    {
        Revision = revision;
        Metadata = metadata;
        Badges = badges;
        Probes = probes;
        AwardImages = awardImages;
        BadgesById = badges.GroupBy(b => b.Id).ToDictionary(g => g.Key, g => g.First());
        ProbesById = probes.GroupBy(p => p.Id).ToDictionary(g => g.Key, g => g.First());
    }

    public long Revision { get; }
    public BadgesMetadataDto Metadata { get; }
    public IReadOnlyList<BadgeDto> Badges { get; }
    public IReadOnlyList<ProbeModel> Probes { get; }
    public IReadOnlyDictionary<int, CatalogImagesModel> AwardImages { get; }
    public IReadOnlyDictionary<string, BadgeDto> BadgesById { get; }
    public IReadOnlyDictionary<string, ProbeModel> ProbesById { get; }

    /// <summary>The ступені and senior відзначення, ступені first.</summary>
    public IReadOnlyList<CatalogAwardDto> Awards
    {
        get => _honours;
        init
        {
            _honours = value;
            AwardsById = value.GroupBy(item => item.Id).ToDictionary(g => g.Key, g => g.First());
        }
    }

    public IReadOnlyDictionary<string, CatalogAwardDto> AwardsById { get; private init; } =
        new Dictionary<string, CatalogAwardDto>();

    private readonly IReadOnlyList<CatalogAwardDto> _honours = [];
}

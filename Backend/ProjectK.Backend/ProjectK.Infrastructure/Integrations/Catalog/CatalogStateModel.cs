using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Models.ProbesAndBadgesModule;

namespace ProjectK.Infrastructure.Integrations.Catalog;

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

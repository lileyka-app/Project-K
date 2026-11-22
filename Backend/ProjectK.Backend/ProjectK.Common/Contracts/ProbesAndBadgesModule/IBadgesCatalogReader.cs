using ProjectK.Common.Dtos.ProbesAndBadgesModule;

namespace ProjectK.Common.Contracts.ProbesAndBadgesModule;

public interface IBadgesCatalogReader
{
    BadgesMetadataDto GetBadgesMetadata();

    IReadOnlyList<BadgeDto> GetBadges(int take);

    BadgeDto? GetBadgeById(string id);
}

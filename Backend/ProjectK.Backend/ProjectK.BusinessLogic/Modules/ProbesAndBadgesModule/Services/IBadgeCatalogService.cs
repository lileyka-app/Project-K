using ProjectK.Common.Dtos.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;

/// <summary>The вмілості catalogue as the module shows it.</summary>
internal interface IBadgeCatalogService
{
    BadgesMetadataDto GetBadgesMetadata();

    IReadOnlyList<BadgeDto> GetBadges(int take);

    BadgeDto? GetBadgeById(string id);
}

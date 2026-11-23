using ProjectK.Common.Dtos.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Models;

internal sealed class KurinCatalogViewModel
{
    private readonly HashSet<string> _badgeIds;

    public KurinCatalogViewModel(IReadOnlyList<BadgeDto> badges)
    {
        Badges = badges;
        _badgeIds = badges.Select(b => b.Id).ToHashSet(StringComparer.Ordinal);
    }

    public IReadOnlyList<BadgeDto> Badges { get; }

    public bool OffersBadge(string badgeId) => _badgeIds.Contains(badgeId);
}

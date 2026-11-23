using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Models.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;

/// <summary>Answers <see cref="ProgressCatalogService"/> straight from the catalogue.</summary>
internal sealed class ProgressCatalogService
{
    private readonly IProbesCatalogService _probes;
    private readonly IBadgesCatalogService _badges;

    public ProgressCatalogService(IProbesCatalogService probes, IBadgesCatalogService badges)
    {
        _probes = probes;
        _badges = badges;
    }

    public IReadOnlyList<CatalogProbeModel> GetCatalogProbes()
    {
        return _probes
            .GetAll()
            .Select(probe => new CatalogProbeModel(
                probe.Id,
                probe.Title,
                probe.Points.Select(point => point.Id).ToList()))
            .ToList();
    }

    public IReadOnlyList<string> GetBadgeIds()
    {
        return _badges
            .GetAll()
            .Select(badge => badge.Id)
            .ToList();
    }

    public string GetBadgeTitle(string badgeId)
    {
        var badge = _badges.GetAll().FirstOrDefault(candidate => string.Equals(candidate.Id, badgeId, StringComparison.OrdinalIgnoreCase));
        return badge?.Title is { Length: > 0 } title ? title : badgeId;
    }
}

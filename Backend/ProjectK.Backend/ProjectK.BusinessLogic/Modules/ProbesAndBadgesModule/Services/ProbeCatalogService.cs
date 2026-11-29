using Microsoft.Extensions.Caching.Memory;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.Catalog;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Models.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;

/// <summary>The probe and badge catalogue as the module shows it and as its door answers it.</summary>
internal interface IProbeCatalogService
{
    IReadOnlyList<ProbeSummaryDto> GetProbeSummaries();

    GroupedProbeDto? GetGroupedProbeById(string probeId);

    /// <summary>Every проба of the catalogue with its point ids, for the progress the door answers.</summary>
    IReadOnlyList<CatalogProbeModel> GetCatalogProbes();

    IReadOnlyList<string> GetBadgeIds();

    /// <summary>The вмілість as the catalogue names it; its id when the catalogue has no title.</summary>
    string GetBadgeTitle(string badgeId);
}

internal sealed class ProbeCatalogService : IProbeCatalogService
{
    private readonly IProbesCatalogService _probesCatalog;
    private readonly IMemoryCache _cache;
    private readonly IBadgesCatalogService _badges;

    public ProbeCatalogService(IProbesCatalogService probesCatalog, IMemoryCache cache, IBadgesCatalogService badges)
    {
        _probesCatalog = probesCatalog;
        _cache = cache;
        _badges = badges;
    }

    private static readonly TimeSpan CatalogCacheTtl = TimeSpan.FromHours(6);

    public IReadOnlyList<ProbeSummaryDto> GetProbeSummaries()
    {
        // Keyed by the catalogue's version, so a new edition shows up with the fetch that brought it.
        return _cache.GetOrCreate($"catalog:probes:list:{_probesCatalog.Version}", entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CatalogCacheTtl;
            return _probesCatalog
                .GetAll()
                .Select(CatalogMapping.ToSummaryDto)
                .ToList();
        })!;
    }

    public GroupedProbeDto? GetGroupedProbeById(string probeId)
    {
        var cacheKey = $"catalog:probes:grouped:{_probesCatalog.Version}:{probeId}";

        if (_cache.TryGetValue(cacheKey, out GroupedProbeDto? cachedProbe))
        {
            return cachedProbe;
        }

        var probe = _probesCatalog.GetById(probeId);
        if (probe is null)
        {
            return null;
        }

        var response = CatalogMapping.ToGroupedDto(probe);
        _cache.Set(cacheKey, response, CatalogCacheTtl);

        return response;
    }

    public IReadOnlyList<CatalogProbeModel> GetCatalogProbes()
    {
        return _probesCatalog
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

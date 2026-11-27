using Microsoft.Extensions.Caching.Memory;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.Catalog;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;

/// <summary>The probe catalogue as the module shows it.</summary>
internal interface IProbeCatalogService
{
    IReadOnlyList<ProbeSummaryDto> GetProbeSummaries();

    GroupedProbeDto? GetGroupedProbeById(string probeId);
}

internal sealed class ProbeCatalogService : IProbeCatalogService
{
    private static readonly TimeSpan CatalogCacheTtl = TimeSpan.FromHours(6);

    private readonly IProbesCatalogService _probesCatalog;
    private readonly IMemoryCache _cache;

    public ProbeCatalogService(IProbesCatalogService probesCatalog, IMemoryCache cache)
    {
        _probesCatalog = probesCatalog;
        _cache = cache;
    }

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
}

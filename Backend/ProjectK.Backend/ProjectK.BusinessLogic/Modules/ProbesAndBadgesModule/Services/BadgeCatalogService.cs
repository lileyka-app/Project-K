using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;

/// <summary>The вмілості catalogue as the module shows it.</summary>
internal interface IBadgeCatalogService
{
    BadgesMetadataDto GetBadgesMetadata();

    IReadOnlyList<BadgeDto> GetBadges(int take);

    BadgeDto? GetBadgeById(string id);
}

internal sealed class BadgeCatalogService : IBadgeCatalogService
{
    // Every key carries the catalogue's version: the catalogue changes under this cache (a new
    // fetch, a renamed край), and a six-hour entry would keep serving the old one.
    private static readonly TimeSpan CatalogCacheTtl = TimeSpan.FromHours(6);

    private readonly IBadgesCatalogService _badgesCatalog;
    private readonly IMemoryCache _cache;
    private readonly ILogger<BadgeCatalogService> _logger;

    public BadgeCatalogService(
        IBadgesCatalogService badgesCatalog,
        IMemoryCache cache,
        ILogger<BadgeCatalogService> logger)
    {
        _badgesCatalog = badgesCatalog;
        _cache = cache;
        _logger = logger;
    }

    public BadgesMetadataDto GetBadgesMetadata()
    {
        var cacheKey = $"catalog:badges:metadata:{_badgesCatalog.Version}";

        if (_cache.TryGetValue(cacheKey, out BadgesMetadataDto? cachedMetadata))
        {
            _logger.LogDebug("Badges cache hit. Key={CacheKey}", cacheKey);
            return cachedMetadata!;
        }

        _logger.LogDebug("Badges cache miss. Key={CacheKey}", cacheKey);

        var metadata = _badgesCatalog.Metadata;
        _cache.Set(cacheKey, metadata, CatalogCacheTtl);

        _logger.LogDebug(
            "Badges cache set. Key={CacheKey}, TtlMinutes={TtlMinutes}",
            cacheKey,
            CatalogCacheTtl.TotalMinutes);

        return metadata;
    }

    public IReadOnlyList<BadgeDto> GetBadges(int take)
    {
        var safeTake = PagingRules.Take(take, 1000);
        var cacheKey = $"catalog:badges:list:{_badgesCatalog.Version}:{safeTake}";

        if (_cache.TryGetValue(cacheKey, out IReadOnlyList<BadgeDto>? cachedBadges))
        {
            _logger.LogDebug(
                "Badges cache hit. Key={CacheKey}, Take={Take}",
                cacheKey,
                safeTake);
            return cachedBadges!;
        }

        _logger.LogDebug(
            "Badges cache miss. Key={CacheKey}, Take={Take}",
            cacheKey,
            safeTake);

        var badges = _badgesCatalog.GetAll().Take(safeTake).ToList().AsReadOnly();
        _cache.Set(cacheKey, badges, CatalogCacheTtl);

        _logger.LogDebug(
            "Badges cache set. Key={CacheKey}, Take={Take}, TtlMinutes={TtlMinutes}",
            cacheKey,
            safeTake,
            CatalogCacheTtl.TotalMinutes);

        return badges;
    }

    public BadgeDto? GetBadgeById(string id)
    {
        var cacheKey = $"catalog:badges:by-id:{_badgesCatalog.Version}:{id}";

        if (_cache.TryGetValue(cacheKey, out BadgeDto? cachedBadge))
        {
            _logger.LogDebug("Badges cache hit. Key={CacheKey}, Id={BadgeId}", cacheKey, id);
            return cachedBadge;
        }

        _logger.LogDebug("Badges cache miss. Key={CacheKey}, Id={BadgeId}", cacheKey, id);

        var badge = _badgesCatalog.GetById(id);
        if (badge is not null)
        {
            _cache.Set(cacheKey, badge, CatalogCacheTtl);
            _logger.LogDebug(
                "Badges cache set. Key={CacheKey}, Id={BadgeId}, TtlMinutes={TtlMinutes}",
                cacheKey,
                id,
                CatalogCacheTtl.TotalMinutes);
        }
        else
        {
            _logger.LogDebug("Badges cache skip. Key={CacheKey}, Id={BadgeId}, Reason=NotFound", cacheKey, id);
        }

        return badge;
    }
}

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

internal sealed class BadgeCatalogService(
    IBadgesCatalogService badgesCatalog,
    IMemoryCache cache,
    ILogger<BadgeCatalogService> logger)
    : IBadgeCatalogService
{
    // Every key carries the catalogue's version: the catalogue changes under this cache (a new
    // fetch, a renamed край), and a six-hour entry would keep serving the old one.
    private static readonly TimeSpan CatalogCacheTtl = TimeSpan.FromHours(6);

    public BadgesMetadataDto GetBadgesMetadata()
    {
        var cacheKey = $"catalog:badges:metadata:{badgesCatalog.Version}";

        if (cache.TryGetValue(cacheKey, out BadgesMetadataDto? cachedMetadata))
        {
            logger.LogDebug("Badges cache hit. Key={CacheKey}", cacheKey);
            return cachedMetadata!;
        }

        logger.LogDebug("Badges cache miss. Key={CacheKey}", cacheKey);

        var metadata = badgesCatalog.Metadata;
        cache.Set(cacheKey, metadata, CatalogCacheTtl);

        logger.LogDebug(
            "Badges cache set. Key={CacheKey}, TtlMinutes={TtlMinutes}",
            cacheKey,
            CatalogCacheTtl.TotalMinutes);

        return metadata;
    }

    public IReadOnlyList<BadgeDto> GetBadges(int take)
    {
        var safeTake = PagingRules.Take(take, 1000);
        var cacheKey = $"catalog:badges:list:{badgesCatalog.Version}:{safeTake}";

        if (cache.TryGetValue(cacheKey, out IReadOnlyList<BadgeDto>? cachedBadges))
        {
            logger.LogDebug(
                "Badges cache hit. Key={CacheKey}, Take={Take}",
                cacheKey,
                safeTake);
            return cachedBadges!;
        }

        logger.LogDebug(
            "Badges cache miss. Key={CacheKey}, Take={Take}",
            cacheKey,
            safeTake);

        var badges = badgesCatalog.GetAll().Take(safeTake).ToList().AsReadOnly();
        cache.Set(cacheKey, badges, CatalogCacheTtl);

        logger.LogDebug(
            "Badges cache set. Key={CacheKey}, Take={Take}, TtlMinutes={TtlMinutes}",
            cacheKey,
            safeTake,
            CatalogCacheTtl.TotalMinutes);

        return badges;
    }

    public BadgeDto? GetBadgeById(string id)
    {
        var cacheKey = $"catalog:badges:by-id:{badgesCatalog.Version}:{id}";

        if (cache.TryGetValue(cacheKey, out BadgeDto? cachedBadge))
        {
            logger.LogDebug("Badges cache hit. Key={CacheKey}, Id={BadgeId}", cacheKey, id);
            return cachedBadge;
        }

        logger.LogDebug("Badges cache miss. Key={CacheKey}, Id={BadgeId}", cacheKey, id);

        var badge = badgesCatalog.GetById(id);
        if (badge is not null)
        {
            cache.Set(cacheKey, badge, CatalogCacheTtl);
            logger.LogDebug(
                "Badges cache set. Key={CacheKey}, Id={BadgeId}, TtlMinutes={TtlMinutes}",
                cacheKey,
                id,
                CatalogCacheTtl.TotalMinutes);
        }
        else
        {
            logger.LogDebug("Badges cache skip. Key={CacheKey}, Id={BadgeId}, Reason=NotFound", cacheKey, id);
        }

        return badge;
    }
}

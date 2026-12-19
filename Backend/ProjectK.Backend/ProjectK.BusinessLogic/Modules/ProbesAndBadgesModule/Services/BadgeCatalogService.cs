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

internal sealed partial class BadgeCatalogService(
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
            LogBadgesCacheHit(logger, cacheKey);
            return cachedMetadata!;
        }

        LogBadgesCacheMiss(logger, cacheKey);

        var metadata = badgesCatalog.Metadata;
        cache.Set(cacheKey, metadata, CatalogCacheTtl);

        LogBadgesCacheSet(logger, cacheKey, CatalogCacheTtl.TotalMinutes);

        return metadata;
    }

    public IReadOnlyList<BadgeDto> GetBadges(int take)
    {
        var safeTake = PagingRules.Take(take, 1000);
        var cacheKey = $"catalog:badges:list:{badgesCatalog.Version}:{safeTake}";

        if (cache.TryGetValue(cacheKey, out IReadOnlyList<BadgeDto>? cachedBadges))
        {
            LogBadgesCacheHitTop(logger, cacheKey, safeTake);
            return cachedBadges!;
        }

        LogBadgesCacheMissTop(logger, cacheKey, safeTake);

        var badges = badgesCatalog.GetAll().Take(safeTake).ToList().AsReadOnly();
        cache.Set(cacheKey, badges, CatalogCacheTtl);

        LogBadgesCacheSetTop(logger, cacheKey, safeTake, CatalogCacheTtl.TotalMinutes);

        return badges;
    }

    public BadgeDto? GetBadgeById(string id)
    {
        var cacheKey = $"catalog:badges:by-id:{badgesCatalog.Version}:{id}";

        if (cache.TryGetValue(cacheKey, out BadgeDto? cachedBadge))
        {
            LogBadgeCacheHit(logger, cacheKey, id);
            return cachedBadge;
        }

        LogBadgeCacheMiss(logger, cacheKey, id);

        var badge = badgesCatalog.GetById(id);
        if (badge is not null)
        {
            cache.Set(cacheKey, badge, CatalogCacheTtl);
            LogBadgeCacheSet(logger, cacheKey, id, CatalogCacheTtl.TotalMinutes);
        }
        else
        {
            LogBadgeCacheSkip(logger, cacheKey, id);
        }

        return badge;
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Badges cache hit. Key={CacheKey}")]
    private static partial void LogBadgesCacheHit(ILogger logger, string cacheKey);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Badges cache miss. Key={CacheKey}")]
    private static partial void LogBadgesCacheMiss(ILogger logger, string cacheKey);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Badges cache set. Key={CacheKey}, TtlMinutes={TtlMinutes}")]
    private static partial void LogBadgesCacheSet(ILogger logger, string cacheKey, double ttlMinutes);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Badges cache hit. Key={CacheKey}, Take={Take}")]
    private static partial void LogBadgesCacheHitTop(ILogger logger, string cacheKey, int take);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Badges cache miss. Key={CacheKey}, Take={Take}")]
    private static partial void LogBadgesCacheMissTop(ILogger logger, string cacheKey, int take);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Badges cache set. Key={CacheKey}, Take={Take}, TtlMinutes={TtlMinutes}")]
    private static partial void LogBadgesCacheSetTop(ILogger logger, string cacheKey, int take, double ttlMinutes);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Badges cache hit. Key={CacheKey}, Id={BadgeId}")]
    private static partial void LogBadgeCacheHit(ILogger logger, string cacheKey, string badgeId);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Badges cache miss. Key={CacheKey}, Id={BadgeId}")]
    private static partial void LogBadgeCacheMiss(ILogger logger, string cacheKey, string badgeId);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Badges cache set. Key={CacheKey}, Id={BadgeId}, TtlMinutes={TtlMinutes}")]
    private static partial void LogBadgeCacheSet(ILogger logger, string cacheKey, string badgeId, double ttlMinutes);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Badges cache skip. Key={CacheKey}, Id={BadgeId}, Reason=NotFound")]
    private static partial void LogBadgeCacheSkip(ILogger logger, string cacheKey, string badgeId);
}

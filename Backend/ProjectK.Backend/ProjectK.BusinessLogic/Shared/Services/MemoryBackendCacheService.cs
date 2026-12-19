using System.Collections.Concurrent;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using ProjectK.BusinessLogic.Shared.Models;

namespace ProjectK.BusinessLogic.Shared.Services;

public sealed partial class MemoryBackendCacheService(
    IMemoryCache memoryCache,
    ILogger<MemoryBackendCacheService> logger)
    : IBackendCacheService
{
    private const string KeyVersion = "v1";
    private readonly ConcurrentDictionary<string, byte> _knownKeys = new();
    private readonly ConcurrentDictionary<string, long> _prefixGenerations = new();
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _keyLocks = new();

    public async Task<T> GetOrCreateAsync<T>(
        CachePolicyModel policy,
        string key,
        Func<CancellationToken, Task<T>> factory,
        CancellationToken cancellationToken,
        CacheScopeContextModel? scopeContext = null)
    {
        var cacheKey = BuildCacheKey(policy, key, scopeContext);

        if (memoryCache.TryGetValue(cacheKey, out T? cachedValue))
        {
            LogCacheHit(logger, policy.Prefix, policy.Scope, cacheKey);
            return cachedValue!;
        }

        var keyLock = _keyLocks.GetOrAdd(cacheKey, _ => new SemaphoreSlim(1, 1));
        await keyLock.WaitAsync(cancellationToken);
        try
        {
            if (memoryCache.TryGetValue(cacheKey, out cachedValue))
            {
                LogCacheHit(logger, policy.Prefix, policy.Scope, cacheKey);
                return cachedValue!;
            }

            LogCacheMiss(logger, policy.Prefix, policy.Scope, cacheKey);

            var value = await factory(cancellationToken);
            memoryCache.Set(
                cacheKey,
                value,
                new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = policy.Ttl,
                    Size = 1
                }.RegisterPostEvictionCallback(static (evictedKey, _, _, state) =>
                {
                    if (evictedKey is string cacheKeyValue && state is MemoryBackendCacheService cache)
                    {
                        cache.ForgetKey(cacheKeyValue);
                    }
                }, this));

            _knownKeys.TryAdd(cacheKey, 0);

            return value;
        }
        finally
        {
            keyLock.Release();
        }
    }

    public void Invalidate(CachePolicyModel policy)
    {
        InvalidateByPrefix(policy.Prefix);
    }

    public void InvalidateByPrefix(string prefix)
    {
        var normalizedPrefix = NormalizePart(prefix);
        _prefixGenerations.AddOrUpdate(normalizedPrefix, 1, (_, current) => current + 1);
        var cachePrefix = $"{KeyVersion}:{normalizedPrefix}:";
        var invalidatedCount = 0;

        foreach (var key in _knownKeys.Keys.Where(key => key.StartsWith(cachePrefix, StringComparison.Ordinal)))
        {
            memoryCache.Remove(key);
            ForgetKey(key);
            invalidatedCount++;
        }

        LogCacheInvalidate(logger, prefix, normalizedPrefix, _prefixGenerations[normalizedPrefix], invalidatedCount);
    }

    private string BuildCacheKey(CachePolicyModel policy, string key, CacheScopeContextModel? scopeContext)
    {
        var normalizedPrefix = NormalizePart(policy.Prefix);
        var generation = _prefixGenerations.GetOrAdd(normalizedPrefix, 0);

        return string.Join(
            ':',
            KeyVersion,
            normalizedPrefix,
            $"g{generation}",
            ResolveScopeKey(policy, scopeContext),
            NormalizePart(key));
    }

    private void ForgetKey(string cacheKey)
    {
        _knownKeys.TryRemove(cacheKey, out _);
        _keyLocks.TryRemove(cacheKey, out _);
    }

    private static string ResolveScopeKey(CachePolicyModel policy, CacheScopeContextModel? scopeContext)
    {
        return policy.Scope switch
        {
            CacheScope.Shared => "shared",
            CacheScope.User => $"user:{RequireUserId(scopeContext)}",
            CacheScope.PermissionContext => $"permission:{ResolvePermissionContext(scopeContext)}",
            CacheScope.UserPermissionContext => $"user-permission:{RequireUserId(scopeContext)}:{ResolvePermissionContext(scopeContext)}",
            _ => throw new ArgumentOutOfRangeException(nameof(policy), $"Unsupported cache scope: {policy.Scope}")
        };
    }

    private static Guid RequireUserId(CacheScopeContextModel? scopeContext)
    {
        return scopeContext?.UserId
            ?? throw new InvalidOperationException("User-scoped cache requires a user id.");
    }

    private static string ResolvePermissionContext(CacheScopeContextModel? scopeContext)
    {
        if (scopeContext is null)
        {
            throw new InvalidOperationException("Permission-scoped cache requires a scope context.");
        }

        var roles = scopeContext.Roles.Count == 0
            ? "no-role"
            : string.Join(',', scopeContext.Roles.Order(StringComparer.OrdinalIgnoreCase));

        return $"kurin:{scopeContext.KurinKey?.ToString() ?? "none"}:roles:{roles}";
    }

    private static string NormalizePart(string value)
    {
        return value
            .Trim()
            .Replace(' ', '-')
            .Replace(':', '_')
            .ToLowerInvariant();
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Cache Hit: PolicyPrefix={PolicyPrefix}, Scope={Scope}, NormalizedKey={NormalizedKey}")]
    private static partial void LogCacheHit(ILogger logger, string policyPrefix, CacheScope scope, string normalizedKey);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Cache Miss: PolicyPrefix={PolicyPrefix}, Scope={Scope}, NormalizedKey={NormalizedKey}")]
    private static partial void LogCacheMiss(ILogger logger, string policyPrefix, CacheScope scope, string normalizedKey);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Cache Invalidate: Prefix={Prefix}, NormalizedPrefix={NormalizedPrefix}, Generation={Generation}, InvalidatedCount={InvalidatedCount}")]
    private static partial void LogCacheInvalidate(ILogger logger, string prefix, string normalizedPrefix, long generation, int invalidatedCount);
}

using ProjectK.BusinessLogic.Shared.Models;

namespace ProjectK.BusinessLogic.Shared.Services;

public interface IBackendCacheService
{
    Task<T> GetOrCreateAsync<T>(
        CachePolicyModel policy,
        string key,
        Func<CancellationToken, Task<T>> factory,
        CancellationToken cancellationToken,
        CacheScopeContextModel? scopeContext = null);

    void Invalidate(CachePolicyModel policy);

    void InvalidateByPrefix(string prefix);
}

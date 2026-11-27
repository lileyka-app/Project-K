using ProjectK.Common.Enums.Shared;

namespace ProjectK.BusinessLogic.Shared.Models;

public sealed record CachePolicyModel(
    string Prefix,
    TimeSpan Ttl,
    CacheScope Scope = CacheScope.Shared);

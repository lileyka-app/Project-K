using ProjectK.BusinessLogic.Shared.Models;
using ProjectK.BusinessLogic.Shared.Rules;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Models.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Services;

/// <summary>
/// The <b>where</b> half of <see cref="ResourceAccessService"/>: whether a granted
/// <see cref="Scope"/> reaches a resource in the kurin the current user acts in — the whole
/// kurin, the гуртки they lead, or only their own record.
/// <para>
/// It also guards the youth record of someone who stands in a УСП or УПС kurin: their probes are an
/// archive, they do not enter their own, and only the kurin-wide right changes the rest. That guard only
/// ever refuses, on top of the ordinary check.
/// </para>
/// </summary>
internal sealed class ResourceScopeService
{
    private readonly IResourceScopeRepository _scopeRepository;
    private readonly IResourceScopeReadService _scopeReader;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IBackendCacheService _cache;

    public ResourceScopeService(
        IResourceScopeRepository scopeRepository,
        IResourceScopeReadService scopeReader,
        ICurrentUserContext currentUserContext,
        IBackendCacheService cache)
    {
        _scopeRepository = scopeRepository;
        _scopeReader = scopeReader;
        _currentUserContext = currentUserContext;
        _cache = cache;
    }

    /// <summary>True when the resource is the current user's own record.</summary>
    public async Task<bool> IsCallersOwnAsync(ResourceType resourceType, Guid resourceKey, CancellationToken cancellationToken)
    {
        if (_currentUserContext.UserId is not { } userKey)
        {
            return false;
        }

        return await _scopeRepository.GetMemberAccountKeyAsync(resourceType, resourceKey, cancellationToken) == userKey;
    }

    /// <summary>
    /// Whether <paramref name="grantedScope"/> reaches the resource, which must also stand in the kurin
    /// the current user acts in.
    /// </summary>
    public async Task<ResourceAccessDecisionModel> CheckAsync(
        Scope grantedScope,
        ResourceType scopeResourceType,
        Guid scopeResourceKey,
        CancellationToken cancellationToken)
    {
        var currentKurinKey = _currentUserContext.KurinKey;
        if (currentKurinKey is null)
        {
            return ResourceAccessDecisionModel.Deny("Current user does not have kurin scope claim.");
        }

        var scope = await _scopeRepository.GetScopeAsync(scopeResourceType, scopeResourceKey, currentKurinKey.Value, cancellationToken);
        if (scope is null)
        {
            return ResourceAccessDecisionModel.Deny("Resource was not found or has no resolvable scope.");
        }

        var scopeDecision = await EvaluateAsync(grantedScope, scope, currentKurinKey.Value, cancellationToken);
        if (!scopeDecision.IsAllowed)
        {
            return scopeDecision;
        }

        if (scope.KurinKey != currentKurinKey.Value)
        {
            return ResourceAccessDecisionModel.Deny("Resource belongs to a different kurin scope.");
        }

        return ResourceAccessDecisionModel.Allow("Permission and resource scope checks passed.");
    }

    /// <summary>
    /// Whether <paramref name="grantedScope"/> reaches a resource already resolved to
    /// <paramref name="scope"/>; the kurin it stands in is the caller's to compare.
    /// </summary>
    public async Task<ResourceAccessDecisionModel> EvaluateAsync(
        Scope grantedScope,
        ResourceScopeModel scope,
        Guid currentKurinKey,
        CancellationToken cancellationToken)
    {
        switch (grantedScope)
        {
            case Scope.KurinWide:
                return ResourceAccessDecisionModel.Allow("Kurin-wide permission; validating kurin scope.");

            case Scope.Own:
                return ValidateOwnership(scope);

            case Scope.OwnGroups:
                return await ValidateOwnGroupsAsync(scope, currentKurinKey, cancellationToken);

            default:
                return ResourceAccessDecisionModel.Deny("Unknown access scope.");
        }
    }

    private ResourceAccessDecisionModel ValidateOwnership(ResourceScopeModel scope)
    {
        var currentUserId = _currentUserContext.UserId;
        if (currentUserId is null)
        {
            return ResourceAccessDecisionModel.Deny("Current user id claim is missing.");
        }

        if (!scope.MemberUserKey.HasValue || scope.MemberUserKey.Value != currentUserId.Value)
        {
            return ResourceAccessDecisionModel.Deny("Permission is limited to own resources.");
        }

        return ResourceAccessDecisionModel.Allow("Ownership check passed.");
    }

    private async Task<ResourceAccessDecisionModel> ValidateOwnGroupsAsync(
        ResourceScopeModel scope,
        Guid currentKurinKey,
        CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserContext.UserId;
        if (currentUserId is null)
        {
            return ResourceAccessDecisionModel.Deny("Current user id claim is missing.");
        }

        // Managing one's own record is always allowed within a group-scoped grant.
        if (scope.MemberUserKey.HasValue && scope.MemberUserKey.Value == currentUserId.Value)
        {
            return ResourceAccessDecisionModel.Allow("Own record within group-scoped permission.");
        }

        var ledGroupKeys = await _cache.GetOrCreateAsync(
            BackendCacheRules.MentorScopeReads,
            $"ledgroups:kurin:{currentKurinKey}",
            token => _scopeReader.GetLedGroupKeysAsync(currentUserId.Value, currentKurinKey, token),
            cancellationToken,
            CacheScopeContextModel.From(_currentUserContext));

        if (ledGroupKeys.Count == 0)
        {
            return ResourceAccessDecisionModel.Deny("No groups are led by the current user.");
        }

        var reachesLedGroup =
            (scope.GroupKey.HasValue && ledGroupKeys.Contains(scope.GroupKey.Value))
            || (scope.GroupKeys is not null && scope.GroupKeys.Any(ledGroupKeys.Contains));

        if (!reachesLedGroup)
        {
            return ResourceAccessDecisionModel.Deny("Permission is limited to led groups.");
        }

        return ResourceAccessDecisionModel.Allow("Led-group scope check passed.");
    }

    private const string SeniorProbe = "A senior's probes are an archive: nobody signs or changes them.";
    private const string SeniorOwnYouthRecord = "A senior does not enter their own youth record.";
    private const string SeniorYouthRecordKurinWide = "A senior's youth record is changed only by who holds the kurin-wide right where they stand now.";

    /// <summary>Probes and вмілості: the youth record the guard covers through ordinary permissions.</summary>
    public static bool ChangesYouthRecord(ResourceType resourceType, ResourceAction action) =>
        action != ResourceAction.Read && resourceType is ResourceType.ProbeProgress or ResourceType.BadgeProgress;

    /// <summary>
    /// The refusal for a change to the youth record of someone who stands in a УСП or УПС kurin, or
    /// null when the change may go ahead. Former kurins never get this far: the scope check already
    /// holds them to the kurin the person stands in.
    /// </summary>
    public async Task<ResourceAccessDecisionModel?> RefusalAsync(
        ResourceType resourceType,
        Scope grantedScope,
        ResourceType scopeResourceType,
        Guid scopeResourceKey,
        bool ownerMayChange,
        CancellationToken cancellationToken)
    {
        if (!await _scopeReader.StandsInSeniorKurinAsync(scopeResourceType, scopeResourceKey, cancellationToken))
        {
            return null;
        }

        if (resourceType == ResourceType.ProbeProgress)
        {
            return ResourceAccessDecisionModel.Deny(SeniorProbe);
        }

        if (await IsCallersOwnAsync(scopeResourceType, scopeResourceKey, cancellationToken))
        {
            return ownerMayChange ? null : ResourceAccessDecisionModel.Deny(SeniorOwnYouthRecord);
        }

        return grantedScope == Scope.KurinWide ? null : ResourceAccessDecisionModel.Deny(SeniorYouthRecordKurinWide);
    }
}

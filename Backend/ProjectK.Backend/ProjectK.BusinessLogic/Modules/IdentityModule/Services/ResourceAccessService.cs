using ProjectK.BusinessLogic.Modules.IdentityModule.Rules;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Extensions;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Services;

internal interface IResourceAccessService
{
    Task<ResourceAccessDecisionModel> CheckAccessAsync(
        ResourceType resourceType,
        ResourceAction action,
        Guid resourceKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks <paramref name="resourceType"/> permission but reads the scope from a different entity.
    /// <para>
    /// Signing a probe point is a <c>ProbeProgress</c> permission, yet the route carries the member's
    /// key — the progress record may not exist yet. Without this the endpoints all borrowed
    /// <c>Member:Update</c>, which is how one permission came to cover thirteen operations.
    /// </para>
    /// </summary>
    Task<ResourceAccessDecisionModel> CheckAccessAsync(
        ResourceType resourceType,
        ResourceAction action,
        ResourceType scopeResourceType,
        Guid scopeResourceKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether the kurin's policy lets the caller exercise <paramref name="capability"/> on the
    /// resource: the reach it gives their audiences, checked against the resource's scope the same
    /// way a permission is. This is how a level is checked — a leveled capability shares its
    /// permission with the other levels, so the permission alone cannot tell them apart.
    /// </summary>
    Task<ResourceAccessDecisionModel> CheckCapabilityAsync(
        KurinCapability capability,
        ResourceType scopeResourceType,
        Guid scopeResourceKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The guard on a senior's youth record, for what one endpoint shares with other records: an
    /// УПЮ відзначення beside a senior one, ступені beside the rest of the profile. Allowed when the
    /// person stands in no УСП or УПС kurin. Otherwise only who holds the kurin-wide right in the kurin
    /// they stand in now, and the person themself only where <paramref name="ownerMayChange"/>.
    /// Probes, signed or not, nobody changes. Where the change is a capability the kurin sets level
    /// by level — confirming an award of one level — <paramref name="capability"/> names it, and its
    /// reach counts rather than the widest of the permission it shares.
    /// </summary>
    Task<ResourceAccessDecisionModel> CheckSeniorYouthRecordAsync(
        ResourceType resourceType,
        ResourceAction action,
        Guid memberKey,
        bool ownerMayChange = false,
        CancellationToken cancellationToken = default,
        KurinCapability? capability = null);

    /// <summary>
    /// Every capability the caller may exercise on the resource, worked out from one read of its
    /// scope. Empty when the resource is out of reach altogether.
    /// </summary>
    Task<IReadOnlySet<KurinCapability>> ReachableCapabilitiesAsync(
        ResourceType scopeResourceType,
        Guid scopeResourceKey,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// The single authorization decision point. It answers two orthogonal questions: <b>what</b> the
/// user may do (their <see cref="PermissionModel"/> set, resolved from roles and the kurin's policy by
/// <see cref="ICurrentPermissionsService"/>) and <b>where</b> it applies (the <see cref="Scope"/> of
/// the widest matching permission, checked against the resource's kurin/group/owner by
/// <see cref="ResourceScopeService"/>). On top come two refusals: nobody signs off their own work
/// (<see cref="SignOffRules"/>), and a senior's youth record is guarded by
/// <see cref="SeniorYouthRecordService"/>. Role names are never inspected here beyond the
/// system-admin bypass.
/// </summary>
/// <remarks>
/// The collaborators share this request's user, scope reader and cache, so they are built here
/// rather than injected.
/// </remarks>
internal sealed class ResourceAccessService : IResourceAccessService
{
    private readonly IResourceScopeRepository _scopeRepository;
    private readonly ResourceScopeReadService _scopeReader;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly ICurrentPermissionsService _permissions;
    private readonly ResourceScopeService _scopes;
    private readonly SeniorYouthRecordService _seniorYouthRecord;

    public ResourceAccessService(
        IUnitOfWork unitOfWork,
        ICurrentUserContext currentUserContext,
        IBackendCacheService cache,
        ICurrentPermissionsService permissions)
    {
        _scopeRepository = unitOfWork.ResourceScopes;
        _scopeReader = new ResourceScopeReadService(unitOfWork);
        _currentUserContext = currentUserContext;
        _permissions = permissions;
        _scopes = new ResourceScopeService(_scopeRepository, _scopeReader, currentUserContext, cache);
        _seniorYouthRecord = new SeniorYouthRecordService(_scopeReader, _scopes);
    }

    public Task<ResourceAccessDecisionModel> CheckAccessAsync(
        ResourceType resourceType,
        ResourceAction action,
        Guid resourceKey,
        CancellationToken cancellationToken = default)
        => CheckAccessAsync(resourceType, action, resourceType, resourceKey, cancellationToken);

    public async Task<ResourceAccessDecisionModel> CheckAccessAsync(
        ResourceType resourceType,
        ResourceAction action,
        ResourceType scopeResourceType,
        Guid scopeResourceKey,
        CancellationToken cancellationToken = default)
    {
        if (Precheck() is { } early)
        {
            return early;
        }

        var grantedScope = await _permissions.WidestScopeAsync(resourceType, action, cancellationToken);
        if (grantedScope is null)
        {
            return ResourceAccessDecisionModel.Deny($"No permission for {action} on {resourceType}.");
        }

        if (SignOffRules.SignsOff(resourceType, action) && await _scopes.IsCallersOwnAsync(scopeResourceType, scopeResourceKey, cancellationToken))
        {
            return ResourceAccessDecisionModel.Deny(SignOffRules.OwnSignOff);
        }

        var decision = await _scopes.CheckAsync(grantedScope.Value, scopeResourceType, scopeResourceKey, cancellationToken);
        if (decision.IsAllowed && SeniorYouthRecordService.ChangesYouthRecord(resourceType, action))
        {
            return await _seniorYouthRecord.RefusalAsync(resourceType, grantedScope.Value, scopeResourceType, scopeResourceKey, ownerMayChange: false, cancellationToken)
                   ?? decision;
        }

        if (decision.IsAllowed || action != ResourceAction.Read)
        {
            return decision;
        }

        // A person released from their kurin, or not yet taken into the next one, stands nowhere —
        // and every scope above is a kurin's. Their own record they still read: the history is
        // theirs, not the kurin's. Reading only; changing it is the kurin's again once they stand in one.
        return await _scopes.IsCallersOwnAsync(scopeResourceType, scopeResourceKey, cancellationToken)
            ? ResourceAccessDecisionModel.Allow("Own record, read outside any kurin scope.")
            : decision;
    }

    public async Task<ResourceAccessDecisionModel> CheckCapabilityAsync(
        KurinCapability capability,
        ResourceType scopeResourceType,
        Guid scopeResourceKey,
        CancellationToken cancellationToken = default)
    {
        if (Precheck() is { } early)
        {
            return early;
        }

        var grantedScope = (await _permissions.GetCapabilityScopeAsync(capability, cancellationToken)).ToScope();
        if (grantedScope is null)
        {
            return ResourceAccessDecisionModel.Deny($"The kurin's policy does not give {capability}.");
        }

        if (SignOffRules.Capabilities.Contains(capability) && await _scopes.IsCallersOwnAsync(scopeResourceType, scopeResourceKey, cancellationToken))
        {
            return ResourceAccessDecisionModel.Deny(SignOffRules.OwnSignOff);
        }

        var decision = await _scopes.CheckAsync(grantedScope.Value, scopeResourceType, scopeResourceKey, cancellationToken);
        var descriptor = KurinCapabilityRules.All.First(candidate => candidate.Key == capability);
        if (decision.IsAllowed && SeniorYouthRecordService.ChangesYouthRecord(descriptor.Resource, descriptor.Action))
        {
            return await _seniorYouthRecord.RefusalAsync(descriptor.Resource, grantedScope.Value, scopeResourceType, scopeResourceKey, ownerMayChange: false, cancellationToken)
                   ?? decision;
        }

        return decision;
    }

    public async Task<ResourceAccessDecisionModel> CheckSeniorYouthRecordAsync(
        ResourceType resourceType,
        ResourceAction action,
        Guid memberKey,
        bool ownerMayChange = false,
        CancellationToken cancellationToken = default,
        KurinCapability? capability = null)
    {
        if (Precheck() is { } early)
        {
            return early;
        }

        // A guard on top of the endpoint's own check, not instead of it: it only ever refuses.
        var grantedScope = capability is { } named
            ? (await _permissions.GetCapabilityScopeAsync(named, cancellationToken)).ToScope()
            : await _permissions.WidestScopeAsync(resourceType, action, cancellationToken);
        return await _seniorYouthRecord.RefusalAsync(resourceType, grantedScope ?? Scope.Own, ResourceType.Member, memberKey, ownerMayChange, cancellationToken)
               ?? ResourceAccessDecisionModel.Allow("Not a senior's youth record, or a change it allows.");
    }

    public async Task<IReadOnlySet<KurinCapability>> ReachableCapabilitiesAsync(
        ResourceType scopeResourceType,
        Guid scopeResourceKey,
        CancellationToken cancellationToken = default)
    {
        var reachable = new HashSet<KurinCapability>();
        if (Precheck() is { } early)
        {
            if (early.IsAllowed)
            {
                reachable.UnionWith(KurinCapabilityRules.All.Select(descriptor => descriptor.Key));
            }

            return reachable;
        }

        if (_currentUserContext.KurinKey is not { } currentKurinKey)
        {
            return reachable;
        }

        var scope = await _scopeRepository.GetScopeAsync(scopeResourceType, scopeResourceKey, currentKurinKey, cancellationToken);
        if (scope is null || scope.KurinKey != currentKurinKey)
        {
            return reachable;
        }

        var isOwn = _currentUserContext.UserId is { } userKey && scope.MemberUserKey == userKey;
        var senior = await _scopeReader.StandsInSeniorKurinAsync(scopeResourceType, scopeResourceKey, cancellationToken);
        foreach (var descriptor in KurinCapabilityRules.All)
        {
            if (isOwn && SignOffRules.Capabilities.Contains(descriptor.Key))
            {
                continue;
            }

            var grantedScope = (await _permissions.GetCapabilityScopeAsync(descriptor.Key, cancellationToken)).ToScope();
            var seniorRefuses = senior && SeniorYouthRecordService.ChangesYouthRecord(descriptor.Resource, descriptor.Action)
                && (descriptor.Resource == ResourceType.ProbeProgress || isOwn || grantedScope != Scope.KurinWide);
            if (grantedScope is not null && !seniorRefuses
                && (await _scopes.EvaluateAsync(grantedScope.Value, scope, currentKurinKey, cancellationToken)).IsAllowed)
            {
                reachable.Add(descriptor.Key);
            }
        }

        return reachable;
    }

    /// <summary>
    /// The answer reached before any permission is looked at: deny for nobody, allow for an admin
    /// with no kurin, null to go on.
    /// </summary>
    private ResourceAccessDecisionModel? Precheck()
    {
        if (!_currentUserContext.IsAuthenticated)
        {
            return ResourceAccessDecisionModel.Deny("User is not authenticated.");
        }

        // An unscoped admin is system-wide: that is the /panel view, where there is no kurin to
        // check against. Once they step into a kurin the claim is re-issued and they are held to
        // that scope like anyone else — otherwise browser history reaches other kurins' data.
        if (_currentUserContext.IsInRole(SystemRoleRules.Admin) && _currentUserContext.KurinKey is null)
        {
            return ResourceAccessDecisionModel.Allow("Admin bypass: no kurin scope selected.");
        }

        return null;
    }
}

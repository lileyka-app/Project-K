using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Services;

/// <summary>
/// The current request's permissions in the kurin its token is scoped to, the kurin's policy
/// included. Worked out once per request and kept: every check of one request sees the same answer,
/// and a policy saved a moment ago is seen by the very next request with the same token.
/// </summary>
internal interface ICurrentPermissionsService
{
    /// <summary>Every permission the caller holds here.</summary>
    Task<IReadOnlyCollection<PermissionModel>> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>The widest scope at which the caller holds (resource, action), if any.</summary>
    Task<Scope?> WidestScopeAsync(ResourceType resource, ResourceAction action, CancellationToken cancellationToken = default);

    /// <summary>
    /// How far the kurin's policy lets the caller exercise <paramref name="capability"/>: the widest
    /// reach over the audiences their roles fold into. Leveled capabilities are asked one level at a time.
    /// </summary>
    Task<CapabilityScope> GetCapabilityScopeAsync(KurinCapability capability, CancellationToken cancellationToken = default);
}

/// <summary>
/// Scoped to the request: the roles and kurin come from the token, the policy from
/// <see cref="IKurinCapabilitiesService"/>, and both are worked out on first use only.
/// </summary>
internal sealed class CurrentPermissionsService : ICurrentPermissionsService
{
    private readonly ICurrentUserContext _currentUser;
    private readonly IKurinCapabilitiesService _policies;

    private KurinCapabilitiesModel? _policy;
    private IReadOnlyCollection<PermissionModel>? _permissions;

    public CurrentPermissionsService(ICurrentUserContext currentUser, IKurinCapabilitiesService policies)
    {
        _currentUser = currentUser;
        _policies = policies;
    }

    public async Task<IReadOnlyCollection<PermissionModel>> GetAsync(CancellationToken cancellationToken = default)
    {
        return _permissions ??= RolePermissionRules.Resolve(Roles(), await PolicyAsync(cancellationToken));
    }

    public async Task<Scope?> WidestScopeAsync(
        ResourceType resource,
        ResourceAction action,
        CancellationToken cancellationToken = default)
    {
        return RolePermissionRules.WidestScope(await GetAsync(cancellationToken), resource, action);
    }

    public async Task<CapabilityScope> GetCapabilityScopeAsync(KurinCapability capability, CancellationToken cancellationToken = default)
    {
        var policy = await PolicyAsync(cancellationToken);
        return policy.Reach(capability, PolicyAudienceRules.For(Roles()));
    }

    private IReadOnlyCollection<string> Roles() => _currentUser.Roles ?? [];

    private async Task<KurinCapabilitiesModel> PolicyAsync(CancellationToken cancellationToken)
    {
        if (_policy is not null)
        {
            return _policy;
        }

        _policy = _currentUser.KurinKey is { } kurinKey
            ? await _policies.GetAsync(kurinKey, cancellationToken)
            : KurinCapabilitiesModel.Default;
        return _policy;
    }
}

using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Services;

/// <summary>
/// Scoped to the request: the roles and kurin come from the token, the policy from
/// <see cref="IKurinAccessPolicyService"/>, and both are worked out on first use only.
/// </summary>
internal sealed class CurrentPermissionsService : ICurrentPermissionsService
{
    private readonly ICurrentUserContext _currentUser;
    private readonly IKurinAccessPolicyService _policies;

    private KurinAccessPolicyModel? _policy;
    private IReadOnlyCollection<PermissionModel>? _permissions;

    public CurrentPermissionsService(ICurrentUserContext currentUser, IKurinAccessPolicyService policies)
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

    private async Task<KurinAccessPolicyModel> PolicyAsync(CancellationToken cancellationToken)
    {
        if (_policy is not null)
        {
            return _policy;
        }

        _policy = _currentUser.KurinKey is { } kurinKey
            ? await _policies.GetAsync(kurinKey, cancellationToken)
            : KurinAccessPolicyModel.Default;
        return _policy;
    }
}

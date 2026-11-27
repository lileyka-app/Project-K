using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Services;

/// <inheritdoc />
internal sealed class PermissionService : IPermissionService
{
    private readonly IKurinAccessPolicyService _policies;

    public PermissionService(IKurinAccessPolicyService policies)
    {
        _policies = policies;
    }

    public async Task<IReadOnlyCollection<PermissionModel>> ResolveAsync(
        IEnumerable<string> roles,
        Guid? kurinKey,
        CancellationToken cancellationToken = default)
    {
        var policy = kurinKey is { } key
            ? await _policies.GetAsync(key, cancellationToken)
            : KurinAccessPolicyModel.Default;

        return RolePermissionRules.Resolve(roles, policy);
    }
}

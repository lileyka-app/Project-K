using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Services;

/// <summary>
/// What a set of roles may do in one kurin: the static grants of <see cref="RolePermissionRules"/>
/// plus what that kurin's «Права й видимість» gives them. Anything that needs permissions for a
/// kurin other than the request's own — sign-in, the duties of every kurin a person serves —
/// asks here; the request's own kurin is <see cref="ICurrentPermissions"/>.
/// </summary>
internal interface IPermissionService
{
    /// <summary>
    /// The permissions <paramref name="roles"/> add up to in <paramref name="kurinKey"/>. Without a
    /// kurin there is no policy to read, so the defaults apply.
    /// </summary>
    Task<IReadOnlyCollection<PermissionModel>> ResolveAsync(
        IEnumerable<string> roles,
        Guid? kurinKey,
        CancellationToken cancellationToken = default);
}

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

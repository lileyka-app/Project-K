using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Dtos.IdentityModule;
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

    /// <summary>
    /// What the clients are told about <paramref name="access"/>: roles, kurin and kurin-aware permissions.
    /// Sign-in and refresh both answer through here, so the two never disagree about a person's permissions.
    /// </summary>
    Task<AccessSnapshotDto> CreateSnapshotAsync(AccessContextModel access, CancellationToken cancellationToken = default);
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



    public async Task<AccessSnapshotDto> CreateSnapshotAsync(AccessContextModel access, CancellationToken cancellationToken = default)
    {
        // The kurin's own policy, so the client hides exactly what the server would refuse.
        var permissions = await ResolveAsync(access.Roles, access.KurinKey, cancellationToken);

        return new AccessSnapshotDto
        {
            IsAdmin = access.IsAdmin,
            Roles = [.. access.Roles],
            Permissions = permissions.Select(permission => permission.ToClaimValue()).ToArray(),
            KurinKey = access.KurinKey?.ToString()
        };
    }
}

using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Models.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Services;

/// <summary>
/// Turns a resolved <see cref="AccessContextModel"/> into what the clients are told: sign-in and
/// refresh both answer through here, so the two can never disagree about a person's permissions.
/// </summary>
internal interface IAccessSnapshotService
{
    /// <summary>The roles, kurin and kurin-aware permissions of <paramref name="access"/>.</summary>
    Task<AccessSnapshotDto> CreateAsync(AccessContextModel access, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
internal sealed class AccessSnapshotService : IAccessSnapshotService
{
    private readonly IPermissionService _permissions;

    public AccessSnapshotService(IPermissionService permissions)
    {
        _permissions = permissions;
    }

    public async Task<AccessSnapshotDto> CreateAsync(AccessContextModel access, CancellationToken cancellationToken = default)
    {
        // The kurin's own policy, so the client hides exactly what the server would refuse.
        var permissions = await _permissions.ResolveAsync(access.Roles, access.KurinKey, cancellationToken);

        return new AccessSnapshotDto
        {
            IsAdmin = access.IsAdmin,
            Roles = [.. access.Roles],
            Permissions = permissions.Select(permission => permission.ToClaimValue()).ToArray(),
            KurinKey = access.KurinKey?.ToString()
        };
    }
}

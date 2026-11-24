using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Models.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Services;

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

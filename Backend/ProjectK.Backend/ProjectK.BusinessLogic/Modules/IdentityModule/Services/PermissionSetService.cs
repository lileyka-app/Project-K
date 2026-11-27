using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Models.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Services;

/// <summary>
/// Turns a resolved <see cref="PermissionContextModel"/> into what the clients are told: sign-in and
/// refresh both answer through here, so the two can never disagree about a person's permissions.
/// </summary>
internal interface IPermissionSetService
{
    /// <summary>The roles, kurin and kurin-aware permissions of <paramref name="access"/>.</summary>
    Task<PermissionSetDto> CreateAsync(PermissionContextModel access, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
internal sealed class PermissionSetService : IPermissionSetService
{
    private readonly IPermissionService _permissions;

    public PermissionSetService(IPermissionService permissions)
    {
        _permissions = permissions;
    }

    public async Task<PermissionSetDto> CreateAsync(PermissionContextModel access, CancellationToken cancellationToken = default)
    {
        // The kurin's own policy, so the client hides exactly what the server would refuse.
        var permissions = await _permissions.ResolveAsync(access.Roles, access.KurinKey, cancellationToken);

        return new PermissionSetDto
        {
            IsAdmin = access.IsAdmin,
            Roles = [.. access.Roles],
            Permissions = permissions.Select(permission => permission.ToClaimValue()).ToArray(),
            KurinKey = access.KurinKey?.ToString()
        };
    }
}

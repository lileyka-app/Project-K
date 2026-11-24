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

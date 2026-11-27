using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Models.IdentityModule;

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

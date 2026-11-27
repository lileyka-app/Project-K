using Moq;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.BusinessLogic.Shared.Models;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Tests.TestHelpers;

/// <summary>
/// The real access decision — roles folded into audiences, the kurin's policy, the member's гурток —
/// with only the reads faked: one kurin, one member in one гурток, a policy the test may change.
/// </summary>
internal sealed class PolicyAccess
{
    public Guid KurinKey { get; } = Guid.NewGuid();
    public Guid GroupKey { get; } = Guid.NewGuid();
    public Guid OtherGroupKey { get; } = Guid.NewGuid();
    public Guid MemberKey { get; } = Guid.NewGuid();
    public Guid MemberUserKey { get; } = Guid.NewGuid();
    public Guid ActorUserKey { get; } = Guid.NewGuid();

    public FixedKurinAccessPolicyProvider Policies { get; } = new();

    /// <summary>The гуртки the actor leads; the member's own by default.</summary>
    public List<Guid> LedGroups { get; } = [];

    public PolicyAccess()
    {
        LedGroups.Add(GroupKey);
    }

    public ICurrentUserContext Actor(params string[] roles) => User(ActorUserKey, roles);

    public ICurrentUserContext User(Guid userKey, params string[] roles)
    {
        var held = roles.Append(SystemRoleRules.Member).ToArray();
        var user = new Mock<ICurrentUserContext>();
        user.SetupGet(x => x.IsAuthenticated).Returns(true);
        user.SetupGet(x => x.UserId).Returns(userKey);
        user.SetupGet(x => x.KurinKey).Returns(KurinKey);
        user.SetupGet(x => x.Roles).Returns(held);
        user.Setup(x => x.IsInRole(It.IsAny<string>()))
            .Returns((string role) => held.Contains(role, StringComparer.OrdinalIgnoreCase));
        return user.Object;
    }

    public IIdentityModule ServiceFor(ICurrentUserContext user)
    {
        var scopes = ScopeFacts.Repository();
        scopes.Setup(x => x.GetScopeAsync(It.IsAny<ResourceType>(), MemberKey, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ResourceScopeModel(KurinKey, GroupKey, MemberUserKey));
        scopes.Setup(x => x.GetLedGroupSourcesAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => ScopeFacts.Leading(LedGroups.ToArray()));

        var permissions = new CurrentPermissionsService(user, Policies);
        return IdentityDoor.Over(
            access: new ResourcePermissionService(UnitOfWorks.WithScopes(scopes.Object), user, new PassThroughBackendCache(), permissions),
            permissions: permissions);
    }

    public IIdentityModule PermissionsFor(ICurrentUserContext user) => IdentityDoor.Over(permissions: new CurrentPermissionsService(user, Policies));

    public static string Office(LeadershipType type, OfficeRole role) => SystemRoleRules.ForOffice(type, role);

    public static readonly string Zvyazkovyi = Office(LeadershipType.KV, OfficeRole.Zvyazkovyi);
    public static readonly string Vykhovnyk = Office(LeadershipType.KV, OfficeRole.Vykhovnyk);
    public static readonly string Hurtkovyy = Office(LeadershipType.Group, OfficeRole.Hurtkoviy);

    /// <summary>A policy that sets the given cells and leaves the rest at their defaults.</summary>
    public static KurinCapabilitiesModel With(params (KurinCapability Capability, PolicyAudience Audience, CapabilityScope Reach)[] cells)
    {
        var matrix = cells
            .GroupBy(cell => cell.Capability)
            .ToDictionary(
                row => row.Key.ToString(),
                row => (IReadOnlyDictionary<string, string?>)row.ToDictionary(cell => cell.Audience.ToString(), cell => (string?)cell.Reach.ToString()));
        return KurinCapabilitiesModel.FromMatrix(matrix);
    }
}

/// <summary>A policy provider holding whatever policy the test last set.</summary>
internal sealed class FixedKurinAccessPolicyProvider : IKurinCapabilitiesService
{
    public KurinCapabilitiesModel Policy { get; set; } = KurinCapabilitiesModel.Default;

    public Task<KurinCapabilitiesModel> GetAsync(Guid kurinKey, CancellationToken cancellationToken = default) => Task.FromResult(Policy);

    public void Invalidate()
    {
    }
}

/// <summary>Runs the factory every time, so a test never sees a stale read.</summary>
internal sealed class PassThroughBackendCache : IBackendCacheService
{
    public Task<T> GetOrCreateAsync<T>(
        CachePolicyModel policy,
        string key,
        Func<CancellationToken, Task<T>> factory,
        CancellationToken cancellationToken,
        CacheScopeContextModel? scopeContext = null) => factory(cancellationToken);

    public void Invalidate(CachePolicyModel policy)
    {
    }

    public void InvalidateByPrefix(string prefix)
    {
    }
}

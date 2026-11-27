using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ProjectK.API.Tests.TestHelpers;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.BusinessLogic.Shared.Models;
using ProjectK.BusinessLogic.Shared.Rules;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.API.Tests.Security;

public class ResourcePermissionServiceTests
{
    // System roles that reproduce the historic tiers: Зв'язковий = whole-kurin manager,
    // Гуртковий = group leader, Member = plain user.
    private static readonly string AdminRole = SystemRoleRules.Admin;
    private static readonly string ManagerRole = SystemRoleRules.ForOffice(LeadershipType.KV, OfficeRole.Zvyazkovyi);
    private static readonly string MentorRole = SystemRoleRules.ForOffice(LeadershipType.KV, OfficeRole.Vykhovnyk);
    private static readonly string MemberRole = SystemRoleRules.Member;

    [Fact]
    public async Task UnauthenticatedUser_ShouldBeDenied()
    {
        var fixture = CreateFixture(false, Guid.NewGuid(), null, MemberRole);

        var decision = await fixture.Service.CheckAccessAsync(ResourceType.Member, ResourceAction.Read, Guid.NewGuid());

        Assert.False(decision.IsAllowed);
        Assert.Contains("not authenticated", decision.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Admin_ShouldBypassChecks()
    {
        var fixture = CreateFixture(true, null, null, AdminRole);

        var decision = await fixture.Service.CheckAccessAsync(ResourceType.BadgeProgress, ResourceAction.Manage, Guid.NewGuid());

        Assert.True(decision.IsAllowed);
        Assert.Contains("Admin bypass", decision.Reason);
    }

    [Fact]
    public async Task ScopedAdmin_ShouldBeDeniedForDifferentKurinScope()
    {
        var scopedKurinKey = Guid.NewGuid();
        var otherKurinKey = Guid.NewGuid();
        var memberKey = Guid.NewGuid();

        var fixture = CreateFixture(true, scopedKurinKey, null, AdminRole);
        fixture.Scope(ResourceType.Member, memberKey, new ResourceScopeModel(otherKurinKey, null, null));

        var decision = await fixture.Service.CheckAccessAsync(ResourceType.Member, ResourceAction.Read, memberKey);

        Assert.False(decision.IsAllowed);
        Assert.Contains("different kurin", decision.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ScopedAdmin_ShouldBeAllowedForSameKurinScope()
    {
        var scopedKurinKey = Guid.NewGuid();
        var memberKey = Guid.NewGuid();

        var fixture = CreateFixture(true, scopedKurinKey, null, AdminRole);
        fixture.Scope(ResourceType.Member, memberKey, new ResourceScopeModel(scopedKurinKey, null, null));

        var decision = await fixture.Service.CheckAccessAsync(ResourceType.Member, ResourceAction.Manage, memberKey);

        Assert.True(decision.IsAllowed);
    }

    [Fact]
    public async Task Manager_ShouldBeAllowedForSameKurinScope()
    {
        var kurinKey = Guid.NewGuid();
        var memberKey = Guid.NewGuid();

        var fixture = CreateFixture(true, kurinKey, null, ManagerRole);
        fixture.Scope(ResourceType.Member, memberKey, new ResourceScopeModel(kurinKey, null, null));

        var decision = await fixture.Service.CheckAccessAsync(ResourceType.Member, ResourceAction.Delete, memberKey);

        Assert.True(decision.IsAllowed);
    }

    [Fact]
    public async Task Manager_ShouldBeDeniedForDifferentKurinScope()
    {
        var userKurinKey = Guid.NewGuid();
        var resourceKurinKey = Guid.NewGuid();
        var memberKey = Guid.NewGuid();

        var fixture = CreateFixture(true, userKurinKey, null, ManagerRole);
        fixture.Scope(ResourceType.Member, memberKey, new ResourceScopeModel(resourceKurinKey, null, null));

        var decision = await fixture.Service.CheckAccessAsync(ResourceType.Member, ResourceAction.Update, memberKey);

        Assert.False(decision.IsAllowed);
        Assert.Contains("different kurin", decision.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Manager_ShouldBeDeniedForIrreversibleKurinActions()
    {
        var fixture = CreateFixture(true, Guid.NewGuid(), null, ManagerRole);

        var decision = await fixture.Service.CheckAccessAsync(ResourceType.Kurin, ResourceAction.Delete, Guid.NewGuid());

        Assert.False(decision.IsAllowed);
        Assert.Contains("No permission", decision.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Manager_ShouldBeAllowedToUpdateOwnKurin()
    {
        var kurinKey = Guid.NewGuid();
        var fixture = CreateFixture(true, kurinKey, null, ManagerRole);
        fixture.Scope(ResourceType.Kurin, kurinKey, new ResourceScopeModel(kurinKey, null, null));

        var decision = await fixture.Service.CheckAccessAsync(ResourceType.Kurin, ResourceAction.Update, kurinKey);

        Assert.True(decision.IsAllowed);
    }

    [Fact]
    public async Task Manager_ShouldBeAllowedToReadGroupInOwnKurin()
    {
        var kurinKey = Guid.NewGuid();
        var groupKey = Guid.NewGuid();
        var fixture = CreateFixture(true, kurinKey, null, ManagerRole);
        fixture.Scope(ResourceType.Group, groupKey, new ResourceScopeModel(kurinKey, groupKey, null));

        var decision = await fixture.Service.CheckAccessAsync(ResourceType.Group, ResourceAction.Read, groupKey);

        Assert.True(decision.IsAllowed);
    }

    [Fact]
    public async Task Mentor_ShouldBeDeniedForGroupDeleteAction()
    {
        var fixture = CreateFixture(true, Guid.NewGuid(), Guid.NewGuid(), MentorRole);

        var decision = await fixture.Service.CheckAccessAsync(ResourceType.Group, ResourceAction.Delete, Guid.NewGuid());

        Assert.False(decision.IsAllowed);
        Assert.Contains("No permission", decision.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task User_ShouldBeDeniedForNonReadAction()
    {
        var fixture = CreateFixture(true, Guid.NewGuid(), Guid.NewGuid(), MemberRole);

        var decision = await fixture.Service.CheckAccessAsync(ResourceType.Group, ResourceAction.Create, Guid.NewGuid());

        Assert.False(decision.IsAllowed);
        Assert.Contains("No permission", decision.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task User_ShouldBeAllowedToUpdateOwnMemberProfile()
    {
        var kurinKey = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var memberKey = Guid.NewGuid();

        var fixture = CreateFixture(true, kurinKey, null, new[] { MemberRole }, userId);
        fixture.Scope(ResourceType.Member, memberKey, new ResourceScopeModel(kurinKey, null, userId));

        var decision = await fixture.Service.CheckAccessAsync(ResourceType.Member, ResourceAction.Update, memberKey);

        Assert.True(decision.IsAllowed);
    }

    [Fact]
    public async Task User_ShouldBeDeniedToUpdateAnotherMemberProfile()
    {
        var kurinKey = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var memberKey = Guid.NewGuid();

        var fixture = CreateFixture(true, kurinKey, null, new[] { MemberRole }, userId);
        fixture.Scope(ResourceType.Member, memberKey, new ResourceScopeModel(kurinKey, null, Guid.NewGuid()));

        var decision = await fixture.Service.CheckAccessAsync(ResourceType.Member, ResourceAction.Update, memberKey);

        Assert.False(decision.IsAllowed);
        Assert.Contains("own resources", decision.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Mentor_ShouldBeAllowedToUpdateMemberInOwnGroup()
    {
        var kurinKey = Guid.NewGuid();
        var mentorUserId = Guid.NewGuid();
        var mentorGroupKey = Guid.NewGuid();
        var memberKey = Guid.NewGuid();

        var fixture = CreateFixture(true, kurinKey, mentorGroupKey, new[] { MentorRole }, mentorUserId);
        fixture.Scope(ResourceType.Member, memberKey, new ResourceScopeModel(kurinKey, mentorGroupKey, null));


        var decision = await fixture.Service.CheckAccessAsync(ResourceType.Member, ResourceAction.Update, memberKey);

        Assert.True(decision.IsAllowed);
    }

    [Fact]
    public async Task Mentor_ShouldBeDeniedToUpdateMemberInAnotherGroup()
    {
        var kurinKey = Guid.NewGuid();
        var mentorUserId = Guid.NewGuid();
        var mentorGroupKey = Guid.NewGuid();
        var foreignGroupKey = Guid.NewGuid();
        var memberKey = Guid.NewGuid();

        var fixture = CreateFixture(true, kurinKey, mentorGroupKey, new[] { MentorRole }, mentorUserId);
        fixture.Scope(ResourceType.Member, memberKey, new ResourceScopeModel(kurinKey, foreignGroupKey, null));


        var decision = await fixture.Service.CheckAccessAsync(ResourceType.Member, ResourceAction.Update, memberKey);

        Assert.False(decision.IsAllowed);
        Assert.Contains("led groups", decision.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Mentor_ShouldBeAllowedToUpdateMemberInAssignedSecondaryGroup_WhenAssignmentModelIsImplemented()
    {
        var kurinKey = Guid.NewGuid();
        var mentorUserId = Guid.NewGuid();
        var mentorPrimaryGroupKey = Guid.NewGuid();
        var assignedSecondaryGroupKey = Guid.NewGuid();
        var memberKey = Guid.NewGuid();

        var fixture = CreateFixture(true, kurinKey, mentorPrimaryGroupKey, new[] { MentorRole }, mentorUserId);

        fixture.MentorGroups(assignedSecondaryGroupKey);

        fixture.Scope(ResourceType.Member, memberKey, new ResourceScopeModel(kurinKey, assignedSecondaryGroupKey, null));

        var decision = await fixture.Service.CheckAccessAsync(ResourceType.Member, ResourceAction.Update, memberKey);

        Assert.True(decision.IsAllowed);
    }

    [Fact]
    public async Task UserReadLeadership_ShouldResolveScopeViaGroup()
    {
        var kurinKey = Guid.NewGuid();
        var leadershipKey = Guid.NewGuid();
        var groupKey = Guid.NewGuid();

        var fixture = CreateFixture(true, kurinKey, null, MemberRole);
        fixture.Scope(ResourceType.Leadership, leadershipKey, new ResourceScopeModel(kurinKey, groupKey, null));

        var decision = await fixture.Service.CheckAccessAsync(ResourceType.Leadership, ResourceAction.Read, leadershipKey);

        Assert.True(decision.IsAllowed);
    }

    [Fact]
    public async Task MissingUserKurinScopeClaim_ShouldBeDenied()
    {
        var memberKey = Guid.NewGuid();
        var fixture = CreateFixture(true, null, null, ManagerRole);
        fixture.Scope(ResourceType.Member, memberKey, new ResourceScopeModel(Guid.NewGuid(), null, null));

        var decision = await fixture.Service.CheckAccessAsync(ResourceType.Member, ResourceAction.Read, memberKey);

        Assert.False(decision.IsAllowed);
        Assert.Contains("scope claim", decision.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task PersonStandingNowhere_ShouldReadTheirOwnRecord()
    {
        var userId = Guid.NewGuid();
        var memberKey = Guid.NewGuid();
        var fixture = CreateFixture(true, null, null, new[] { MemberRole }, userId);
        fixture.Owner(ResourceType.Member, memberKey, userId);

        var decision = await fixture.Service.CheckAccessAsync(ResourceType.Member, ResourceAction.Read, memberKey);

        Assert.True(decision.IsAllowed);
    }

    [Fact]
    public async Task PersonStandingNowhere_ShouldNotReadSomeoneElse()
    {
        var userId = Guid.NewGuid();
        var memberKey = Guid.NewGuid();
        var fixture = CreateFixture(true, null, null, new[] { MemberRole }, userId);
        fixture.Owner(ResourceType.Member, memberKey, Guid.NewGuid());

        var decision = await fixture.Service.CheckAccessAsync(ResourceType.Member, ResourceAction.Read, memberKey);

        Assert.False(decision.IsAllowed);
    }

    [Fact]
    public async Task PersonStandingNowhere_ShouldNotChangeTheirOwnRecord()
    {
        var userId = Guid.NewGuid();
        var memberKey = Guid.NewGuid();
        var fixture = CreateFixture(true, null, null, new[] { MemberRole }, userId);
        fixture.Owner(ResourceType.Member, memberKey, userId);

        var decision = await fixture.Service.CheckAccessAsync(ResourceType.Member, ResourceAction.Update, memberKey);

        Assert.False(decision.IsAllowed);
    }

    [Theory]
    [InlineData(ResourceType.ProbeProgress, ResourceAction.Update)]
    [InlineData(ResourceType.ProbeProgress, ResourceAction.Delete)]
    [InlineData(ResourceType.BadgeProgress, ResourceAction.Update)]
    public async Task Leader_ShouldNotSignOffTheirOwnProgress(ResourceType resourceType, ResourceAction action)
    {
        var kurinKey = Guid.NewGuid();
        var groupKey = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var memberKey = Guid.NewGuid();

        foreach (var role in new[] { MentorRole, ManagerRole })
        {
            var fixture = CreateFixture(true, kurinKey, groupKey, new[] { role }, userId);
            fixture.Scope(ResourceType.Member, memberKey, new ResourceScopeModel(kurinKey, groupKey, userId));
            fixture.Owner(ResourceType.Member, memberKey, userId);

            var decision = await fixture.Service.CheckAccessAsync(resourceType, action, ResourceType.Member, memberKey);

            Assert.False(decision.IsAllowed, role);
            Assert.Contains("their own", decision.Reason, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task Leader_ShouldStillSignOffSomeoneElseInTheirGroup()
    {
        var kurinKey = Guid.NewGuid();
        var groupKey = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var memberKey = Guid.NewGuid();
        var memberUserId = Guid.NewGuid();
        var fixture = CreateFixture(true, kurinKey, groupKey, new[] { MentorRole }, userId);
        fixture.Scope(ResourceType.Member, memberKey, new ResourceScopeModel(kurinKey, groupKey, memberUserId));
        fixture.Owner(ResourceType.Member, memberKey, memberUserId);

        var decision = await fixture.Service.CheckAccessAsync(ResourceType.ProbeProgress, ResourceAction.Update, ResourceType.Member, memberKey);

        Assert.True(decision.IsAllowed);
    }

    [Fact]
    public async Task Leader_ShouldNotReachSignOffCapabilitiesOnTheirOwnRecord()
    {
        var kurinKey = Guid.NewGuid();
        var groupKey = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var memberKey = Guid.NewGuid();
        var fixture = CreateFixture(true, kurinKey, groupKey, new[] { ManagerRole }, userId);
        fixture.Scope(ResourceType.Member, memberKey, new ResourceScopeModel(kurinKey, groupKey, userId));
        fixture.Owner(ResourceType.Member, memberKey, userId);

        var reachable = await fixture.Service.ReachableCapabilitiesAsync(ResourceType.Member, memberKey);
        var sign = await fixture.Service.CheckCapabilityAsync(KurinCapability.SignProbe, ResourceType.Member, memberKey);

        Assert.DoesNotContain(KurinCapability.SignProbe, reachable);
        Assert.DoesNotContain(KurinCapability.UnsignProbe, reachable);
        Assert.DoesNotContain(KurinCapability.ReviewBadge, reachable);
        Assert.Contains(KurinCapability.SeeContacts, reachable);
        Assert.False(sign.IsAllowed);
    }

    [Fact]
    public async Task ResourceNotFound_ShouldBeDenied()
    {
        var memberKey = Guid.NewGuid();
        var fixture = CreateFixture(true, Guid.NewGuid(), null, ManagerRole);
        fixture.Scope(ResourceType.Member, memberKey, null);

        var decision = await fixture.Service.CheckAccessAsync(ResourceType.Member, ResourceAction.Read, memberKey);

        Assert.False(decision.IsAllowed);
        Assert.Contains("not found", decision.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ProbeProgressScopeResolution_ShouldAllow_WhenMemberInSameKurin()
    {
        var kurinKey = Guid.NewGuid();
        var memberKey = Guid.NewGuid();
        var probeProgressKey = Guid.NewGuid();

        var fixture = CreateFixture(true, kurinKey, null, ManagerRole);

        fixture.Scope(ResourceType.ProbeProgress, probeProgressKey, new ResourceScopeModel(kurinKey, null, null));

        var decision = await fixture.Service.CheckAccessAsync(ResourceType.ProbeProgress, ResourceAction.Read, probeProgressKey);

        Assert.True(decision.IsAllowed);
    }

    [Fact]
    public async Task BadgeProgressScopeResolution_ShouldDeny_WhenMemberInForeignKurin()
    {
        var userKurinKey = Guid.NewGuid();
        var foreignKurinKey = Guid.NewGuid();
        var memberKey = Guid.NewGuid();
        var badgeProgressKey = Guid.NewGuid();

        var fixture = CreateFixture(true, userKurinKey, null, ManagerRole);

        fixture.Scope(ResourceType.BadgeProgress, badgeProgressKey, new ResourceScopeModel(foreignKurinKey, null, null));

        var decision = await fixture.Service.CheckAccessAsync(ResourceType.BadgeProgress, ResourceAction.Read, badgeProgressKey);

        Assert.False(decision.IsAllowed);
        Assert.Contains("different kurin", decision.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task MentorScope_ShouldBeResolvedOnce_AcrossRepeatedWriteChecks()
    {
        var kurinKey = Guid.NewGuid();
        var mentorUserId = Guid.NewGuid();
        var groupKey = Guid.NewGuid();
        var memberKey = Guid.NewGuid();

        var (service, scopeReader, _) = CreateCachingFixture(kurinKey, groupKey, mentorUserId);
        scopeReader
            .Setup(x => x.GetScopeAsync(ResourceType.Member, memberKey, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ResourceScopeModel(kurinKey, groupKey, null));

        await service.CheckAccessAsync(ResourceType.Member, ResourceAction.Update, memberKey);
        await service.CheckAccessAsync(ResourceType.Member, ResourceAction.Update, memberKey);

        scopeReader.Verify(
            x => x.GetLedGroupSourcesAsync(mentorUserId, kurinKey, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task MentorScope_ShouldBeReResolved_AfterInvalidation()
    {
        var kurinKey = Guid.NewGuid();
        var mentorUserId = Guid.NewGuid();
        var groupKey = Guid.NewGuid();
        var memberKey = Guid.NewGuid();

        var (service, scopeReader, cache) = CreateCachingFixture(kurinKey, groupKey, mentorUserId);
        scopeReader
            .Setup(x => x.GetScopeAsync(ResourceType.Member, memberKey, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ResourceScopeModel(kurinKey, groupKey, null));

        await service.CheckAccessAsync(ResourceType.Member, ResourceAction.Update, memberKey);
        cache.Invalidate(BackendCacheRules.MentorScopeReads);
        await service.CheckAccessAsync(ResourceType.Member, ResourceAction.Update, memberKey);

        scopeReader.Verify(
            x => x.GetLedGroupSourcesAsync(mentorUserId, kurinKey, It.IsAny<CancellationToken>()),
            Times.Exactly(2));
    }

    private static (ResourcePermissionService Service, Mock<IResourceScopeRepository> ScopeReader, IBackendCacheService Cache) CreateCachingFixture(
        Guid kurinKey,
        Guid groupKey,
        Guid mentorUserId)
    {
        var roleValues = new[] { MentorRole };

        var currentUserContext = new Mock<ICurrentUserContext>();
        currentUserContext.SetupGet(x => x.IsAuthenticated).Returns(true);
        currentUserContext.SetupGet(x => x.KurinKey).Returns(kurinKey);
        currentUserContext.SetupGet(x => x.UserId).Returns(mentorUserId);
        currentUserContext.SetupGet(x => x.Roles).Returns(roleValues);
        currentUserContext
            .Setup(x => x.IsInRole(It.IsAny<string>()))
            .Returns((string role) => roleValues.Contains(role, StringComparer.OrdinalIgnoreCase));

        var scopeReader = ScopeFacts.Repository();
        scopeReader
            .Setup(x => x.GetLedGroupSourcesAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ScopeFacts.Leading(new[] { groupKey }));

        var cache = new MemoryBackendCacheService(new MemoryCache(new MemoryCacheOptions()), NullLogger<MemoryBackendCacheService>.Instance);
        var service = new ResourcePermissionService(Mock.Of<IUnitOfWork>(u => u.ResourceScopes == scopeReader.Object), currentUserContext.Object, cache, new CurrentPermissionsService(currentUserContext.Object, new FixedKurinCapabilities()));
        return (service, scopeReader, cache);
    }

    private static ResourceAccessFixture CreateFixture(
        bool isAuthenticated,
        Guid? kurinKey,
        Guid? groupKey,
        params string[] roles)
    {
        return CreateFixture(isAuthenticated, kurinKey, groupKey, roles, Guid.NewGuid());
    }

    private static ResourceAccessFixture CreateFixture(
        bool isAuthenticated,
        Guid? kurinKey,
        Guid? groupKey,
        string[] roles,
        Guid userId)
    {
        var roleValues = roles;

        var currentUserContext = new Mock<ICurrentUserContext>();
        currentUserContext.SetupGet(x => x.IsAuthenticated).Returns(isAuthenticated);
        currentUserContext.SetupGet(x => x.KurinKey).Returns(kurinKey);
        currentUserContext.SetupGet(x => x.UserId).Returns(userId);
        currentUserContext.SetupGet(x => x.Roles).Returns(roleValues);
        currentUserContext
            .Setup(x => x.IsInRole(It.IsAny<string>()))
            .Returns((string role) => roleValues.Contains(role, StringComparer.OrdinalIgnoreCase));

        var scopeReader = ScopeFacts.Repository();
        scopeReader
            .Setup(x => x.GetScopeAsync(It.IsAny<ResourceType>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ResourceScopeModel?)null);

        // A mentor covers the group they belong to unless a test says otherwise.
        scopeReader
            .Setup(x => x.GetLedGroupSourcesAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ScopeFacts.Leading(groupKey.HasValue ? new[] { groupKey.Value } : Array.Empty<Guid>()));

        var service = new ResourcePermissionService(Mock.Of<IUnitOfWork>(u => u.ResourceScopes == scopeReader.Object), currentUserContext.Object, new PassThroughBackendCache(), new CurrentPermissionsService(currentUserContext.Object, new FixedKurinCapabilities()));
        return new ResourceAccessFixture(service, scopeReader);
    }

    // Runs the factory every time — keeps these authorization tests independent of the
    // real cache. Cache hit/invalidation behaviour is covered by MentorScope_* tests.
    private sealed class PassThroughBackendCache : IBackendCacheService
    {
        public Task<T> GetOrCreateAsync<T>(CachePolicyModel policy, string key, Func<CancellationToken, Task<T>> factory, CancellationToken cancellationToken, CacheScopeContextModel? scopeContext = null)
            => factory(cancellationToken);

        public void Invalidate(CachePolicyModel policy) { }

        public void InvalidateByPrefix(string prefix) { }
    }

    private sealed record ResourceAccessFixture(
        ResourcePermissionService Service,
        Mock<IResourceScopeRepository> ScopeReader)
    {
        public void Scope(ResourceType resourceType, Guid resourceKey, ResourceScopeModel? scope)
        {
            ScopeReader
                .Setup(x => x.GetScopeAsync(resourceType, resourceKey, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(scope);
        }

        public void Owner(ResourceType resourceType, Guid resourceKey, Guid accountKey)
        {
            ScopeReader
                .Setup(x => x.GetMemberAccountKeyAsync(resourceType, resourceKey, It.IsAny<CancellationToken>()))
                .ReturnsAsync(accountKey);
        }

        public void MentorGroups(params Guid[] groupKeys)
        {
            ScopeReader
                .Setup(x => x.GetLedGroupSourcesAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(ScopeFacts.Leading(groupKeys));
        }
    }
}

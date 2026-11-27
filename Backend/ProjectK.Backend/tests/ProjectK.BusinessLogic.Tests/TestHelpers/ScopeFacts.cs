using Moq;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.KurinModule;

namespace ProjectK.BusinessLogic.Tests.TestHelpers;

/// <summary>
/// Stored facts a faked <see cref="IResourceScopeRepository"/> hands back, shaped so the real rules
/// give the answer a test wants, and the real <see cref="ResourceScopeReadService"/> over it.
/// </summary>
internal static class ScopeFacts
{
    /// <summary>Facts under which the account leads exactly these гуртки: offices, nothing else.</summary>
    public static LedGroupSourcesRowModel Leading(IEnumerable<Guid> groupKeys) => new([.. groupKeys], [], null);

    /// <summary>Open memberships that make the person a senior, or none at all.</summary>
    public static IReadOnlyList<MembershipUladRowModel> Standing(bool senior) =>
        senior ? [new MembershipUladRowModel(MembershipKind.Staff, Ulad.USP)] : [];

    /// <summary>The real reader, asking <paramref name="repository"/>.</summary>
    public static IResourceScopeReadService Reader(IResourceScopeRepository repository) =>
        new ResourceScopeReadService(UnitOfWorks.WithScopes(repository));

    /// <summary>The identity door whose scope answers come from <see cref="Reader"/>, for another module's class.</summary>
    public static IIdentityModule Door(IResourceScopeRepository repository) => IdentityDoor.Over(scopes: Reader(repository));

    /// <summary>
    /// A faked repository under which nobody stands anywhere and nobody leads anything until the test
    /// sets otherwise; a bare mock would hand the rules null.
    /// </summary>
    public static Mock<IResourceScopeRepository> Repository()
    {
        var repository = new Mock<IResourceScopeRepository>();
        repository.Setup(r => r.GetOpenMembershipUladsAsync(It.IsAny<ResourceType>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Standing(false));
        repository.Setup(r => r.GetLedGroupSourcesAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Leading([]));
        return repository;
    }
}

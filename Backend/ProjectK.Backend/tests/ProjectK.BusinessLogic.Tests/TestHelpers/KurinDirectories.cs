using Moq;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Models.KurinModule;

namespace ProjectK.BusinessLogic.Tests.TestHelpers;

/// <summary>The kurin's real directories over a test's unit of work, so its Groups, Kurins and KurinTags setups answer.</summary>
internal static class KurinDirectories
{
    /// <summary>
    /// The door with the real kurin, office and tag services over the test's unit of work, the way the module
    /// reads them; memberships, tag visibility and the rest ask <paramref name="rest"/>.
    /// </summary>
    public static IKurinModule Reads(IUnitOfWork unitOfWork, IKurinModule? rest = null)
    {
        var fallback = rest ?? Mock.Of<IKurinModule>();
        return KurinDoor.Over(
            fallback,
            kurins: new KurinService(unitOfWork),
            tags: new KurinTagService(KurinDoor.Face<IKurinTagVisibilityService>(fallback), unitOfWork),
            offices: new OfficeService(unitOfWork));
    }

    /// <summary>The door with the real kurin service over the test's unit of work; other faces ask <paramref name="rest"/>.</summary>
    public static IKurinModule Over(IUnitOfWork unitOfWork, IKurinModule? rest = null) =>
        KurinDoor.Over(rest, kurins: new KurinService(unitOfWork));

    /// <summary>A kurin directory that knows no гуртки: a card's offices then come back without one.</summary>
    public static IKurinModule WithoutGroups()
    {
        var directory = new Mock<IKurinModule>();
        directory.Setup(d => d.GetGroupsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, GroupSummaryModel>());
        return directory.Object;
    }

    /// <summary>An office directory for a person who has held no office: their card lists none.</summary>
    public static IKurinModule WithoutOffices(params OfficeDto[] held)
    {
        var directory = new Mock<IKurinModule>();
        directory.Setup(d => d.GetHeldByMemberAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(held);
        return directory.Object;
    }

    /// <summary>A membership directory that holds these records for anyone asked about: the card reads its гілка from them.</summary>
    public static IKurinModule MembershipsOf(params MembershipDto[] records)
    {
        var directory = new Mock<IKurinModule>();
        directory.Setup(d => d.GetForMemberAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(records);
        directory.Setup(d => d.GetHeldByMemberAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        return directory.Object;
    }

    public static IKurinModule TagsOver(IUnitOfWork unitOfWork, IKurinModule? rest = null)
    {
        var fallback = rest ?? Mock.Of<IKurinModule>();
        return KurinDoor.Over(fallback, tags: new KurinTagService(KurinDoor.Face<IKurinTagVisibilityService>(fallback), unitOfWork));
    }
}

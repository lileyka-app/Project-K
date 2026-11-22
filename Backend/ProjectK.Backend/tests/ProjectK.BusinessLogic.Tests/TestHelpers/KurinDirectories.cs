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
    public static IKurinDirectory Over(IUnitOfWork unitOfWork) => new KurinDirectory(unitOfWork);

    /// <summary>A kurin directory that knows no гуртки: a card's offices then come back without one.</summary>
    public static IKurinDirectory WithoutGroups()
    {
        var directory = new Mock<IKurinDirectory>();
        directory.Setup(d => d.GetGroupsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, GroupSummaryModel>());
        return directory.Object;
    }

    /// <summary>An office directory for a person who has held no office: their card lists none.</summary>
    public static IOfficeDirectory WithoutOffices(params LeadershipHistoryDto[] held)
    {
        var directory = new Mock<IOfficeDirectory>();
        directory.Setup(d => d.GetHeldByMemberAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(held);
        return directory.Object;
    }

    /// <summary>A membership directory that holds these records for anyone asked about: the card reads its гілка from them.</summary>
    public static IMembershipDirectory MembershipsOf(params MembershipDto[] records)
    {
        var directory = new Mock<IMembershipDirectory>();
        directory.Setup(d => d.GetForMemberAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(records);
        return directory.Object;
    }

    public static IKurinTagDirectory TagsOver(IUnitOfWork unitOfWork, IKurinTagVisibility? visibility = null)
        => new KurinTagDirectory(visibility ?? Mock.Of<IKurinTagVisibility>(), unitOfWork);
}

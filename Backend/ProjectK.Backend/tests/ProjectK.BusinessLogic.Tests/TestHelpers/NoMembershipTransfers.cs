using Moq;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Entities.KurinModule;

namespace ProjectK.BusinessLogic.Tests.TestHelpers;

/// <summary>A kurin nobody has asked about anyone: closing a membership finds no request to lapse.</summary>
public static class NoMembershipTransfers
{
    public static IMembershipTransferRepository Repository()
    {
        var requests = new Mock<IMembershipTransferRepository>();
        requests
            .Setup(r => r.GetPendingFromAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<MembershipTransfer>());
        return requests.Object;
    }
}

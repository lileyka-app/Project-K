using ProjectK.API.Controllers.IdentityModule;
using ProjectK.BusinessLogic.Modules.AgendaModule.Features.Agenda;
using ProjectK.BusinessLogic.Modules.DuesModule.Features.Member;
using ProjectK.BusinessLogic.Modules.IdentityModule.Features.Duties;
using ProjectK.BusinessLogic.Modules.KurinModule.Features.Group;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.Growth;
using ProjectK.BusinessLogic.Modules.ScoreModule.Features.Member;
using ProjectK.Common.Dtos.AgendaModule;
using ProjectK.Common.Dtos.DuesModule;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Dtos.ScoreModule;

namespace ProjectK.API.Tests.IdentityModule.ControllerTests;

/// <summary>O-18: the «Я» page reads everything at once, and one part that fails leaves the rest.</summary>
public class MyDashboardControllerTests
{
    [Fact]
    public async Task APartThatFails_IsNull_AndTheRestArrive()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.Is<GetMyEventsQuery>(q => q.Days == 7), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ServiceResult<IReadOnlyList<MyEventDto>>(ResultType.Success, []));
        mediator.Setup(m => m.Send(It.IsAny<GetMyTasksQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ServiceResult<IReadOnlyList<MyTaskDto>>(ResultType.Success, []));
        mediator.Setup(m => m.Send(It.IsAny<GetMyGroupsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ServiceResult<IReadOnlyList<MyGroupDto>>(ResultType.Success, []));
        mediator.Setup(m => m.Send(It.IsAny<GetMyGrowthQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ServiceResult<MyGrowthDto>(ResultType.Forbidden, null));
        mediator.Setup(m => m.Send(It.IsAny<GetMyDuesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ServiceResult<IReadOnlyList<MyDuesDto>>(ResultType.Success, []));
        mediator.Setup(m => m.Send(It.IsAny<GetMyScoreQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ServiceResult<IReadOnlyList<MyScoreDto>>(ResultType.Success, []));
        mediator.Setup(m => m.Send(It.IsAny<GetMyDutiesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ServiceResult<MyDutiesDto>(ResultType.Success, new MyDutiesDto { Items = [], HiddenCount = 2 }));

        var result = await new MyDashboardController(mediator.Object).GetDashboard(7);

        var dashboard = (MyDashboardDto)Assert.IsType<OkObjectResult>(result).Value!;
        Assert.Null(dashboard.Growth);
        Assert.NotNull(dashboard.Events);
        Assert.NotNull(dashboard.Tasks);
        Assert.NotNull(dashboard.Groups);
        Assert.NotNull(dashboard.Dues);
        Assert.NotNull(dashboard.Score);
        Assert.Equal(2, dashboard.Duties!.HiddenCount);
    }
}

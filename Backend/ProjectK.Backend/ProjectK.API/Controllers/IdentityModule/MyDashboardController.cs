using ProjectK.BusinessLogic.Modules.AgendaModule.Features.Agenda;
using ProjectK.BusinessLogic.Modules.DuesModule.Features.Member;
using ProjectK.BusinessLogic.Modules.IdentityModule.Features.Duties;
using ProjectK.BusinessLogic.Modules.KurinModule.Features.Group;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.Growth;
using ProjectK.BusinessLogic.Modules.ScoreModule.Features.Member;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Models.Shared;

namespace ProjectK.API.Controllers.IdentityModule;

/// <summary>
/// The «Я» page in one request instead of seven. Each module answers its own part as it does on its
/// own endpoint, one after another on the request's single unit of work. Being signed in is the whole
/// check; every part settles its own rights inside.
/// </summary>
[ApiController]
[Route("api/me")]
[Authorize(Policy = AuthorizationPolicies.RequireUser)]
public class MyDashboardController(IMediator mediator) : ControllerBase
{
    /// <summary>Events of the next <paramref name="days"/> days, tasks, гуртки, growth, dues, points and «Справи».</summary>
    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(MyDashboardDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDashboard([FromQuery] int days = 14) =>
        Ok(new MyDashboardDto
        {
            Events = Part(await mediator.Send(new GetMyEventsQuery(days))),
            Tasks = Part(await mediator.Send(new GetMyTasksQuery())),
            Groups = Part(await mediator.Send(new GetMyGroupsQuery())),
            Growth = Part(await mediator.Send(new GetMyGrowthQuery())),
            Dues = Part(await mediator.Send(new GetMyDuesQuery())),
            Score = Part(await mediator.Send(new GetMyScoreQuery())),
            Duties = Part(await mediator.Send(new GetMyDutiesQuery()))
        });

    private static T? Part<T>(ServiceResult<T> result) where T : class =>
        result.Type == ResultType.Success ? result.Data : null;
}

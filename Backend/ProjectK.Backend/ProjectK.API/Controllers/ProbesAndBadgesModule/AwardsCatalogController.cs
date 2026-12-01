using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.Catalog;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;

namespace ProjectK.API.Controllers.ProbesAndBadgesModule;

/// <summary>The ступені and senior відзначення with their pictures. Read-only, from the catalogue.</summary>
[Route("api/catalog/honours")]
[Authorize(Policy = AuthorizationPolicies.RequireUser)]
[ApiController]
public class AwardsCatalogController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<CatalogAwardDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        var response = await mediator.Send(new GetCatalogAwardsQuery());
        return response.ToActionResult(this);
    }
}

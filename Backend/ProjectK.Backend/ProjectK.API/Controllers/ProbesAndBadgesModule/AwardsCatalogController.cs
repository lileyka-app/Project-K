using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectK.API.Extensions;
using ProjectK.API.Security;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.Catalog;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;

namespace ProjectK.API.Controllers.ProbesAndBadgesModule;

/// <summary>The ступені and senior відзначення with their pictures. Read-only, from the catalogue.</summary>
[Route("api/catalog/honours")]
[Authorize(Policy = AuthorizationPolicies.RequireUser)]
[ApiController]
public class AwardsCatalogController : ControllerBase
{
    private readonly IMediator _mediator;

    public AwardsCatalogController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<CatalogAwardDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        var response = await _mediator.Send(new GetCatalogAwardsQuery());
        return response.ToActionResult(this);
    }
}

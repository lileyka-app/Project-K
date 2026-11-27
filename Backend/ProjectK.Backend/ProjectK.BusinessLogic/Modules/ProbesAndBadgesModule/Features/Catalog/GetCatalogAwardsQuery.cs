using MediatR;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.Catalog;

/// <summary>The ступені and senior відзначення with their pictures, as the catalogue publishes them.</summary>
public sealed record GetCatalogAwardsQuery : IRequest<ServiceResult<IReadOnlyList<CatalogAwardDto>>>;

internal sealed class GetCatalogAwardsQueryHandler : IRequestHandler<GetCatalogAwardsQuery, ServiceResult<IReadOnlyList<CatalogAwardDto>>>
{
    private readonly IAwardsCatalogService _catalog;

    public GetCatalogAwardsQueryHandler(IAwardsCatalogService catalog)
    {
        _catalog = catalog;
    }

    public Task<ServiceResult<IReadOnlyList<CatalogAwardDto>>> Handle(GetCatalogAwardsQuery request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new ServiceResult<IReadOnlyList<CatalogAwardDto>>(ResultType.Success, _catalog.GetAll()));
    }
}

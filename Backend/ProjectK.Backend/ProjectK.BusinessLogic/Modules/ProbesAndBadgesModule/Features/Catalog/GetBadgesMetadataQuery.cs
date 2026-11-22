using MediatR;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.Catalog;

/// <summary>The badge catalogue's categories and levels, for building filters.</summary>
public sealed record GetBadgesMetadataQuery : IRequest<ServiceResult<BadgesMetadataDto>>;

public sealed class GetBadgesMetadataQueryHandler : IRequestHandler<GetBadgesMetadataQuery, ServiceResult<BadgesMetadataDto>>
{
    private readonly IBadgesCatalogReader _catalog;

    public GetBadgesMetadataQueryHandler(IBadgesCatalogReader catalog)
    {
        _catalog = catalog;
    }

    public Task<ServiceResult<BadgesMetadataDto>> Handle(GetBadgesMetadataQuery request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new ServiceResult<BadgesMetadataDto>(ResultType.Success, _catalog.GetBadgesMetadata()));
    }
}

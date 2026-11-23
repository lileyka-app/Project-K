using MediatR;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.ProbesAndBadgesModule;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.Catalog;

/// <summary>The illustration for an award level, coloured or plain, as the catalogue publishes it.</summary>
public sealed record GetAwardImageQuery(int Level, bool Colored) : IRequest<ServiceResult<CatalogImageModel>>;

internal sealed class GetAwardImageQueryHandler : IRequestHandler<GetAwardImageQuery, ServiceResult<CatalogImageModel>>
{
    private readonly IAwardImagesCatalogService _images;

    public GetAwardImageQueryHandler(IAwardImagesCatalogService images)
    {
        _images = images;
    }

    public async Task<ServiceResult<CatalogImageModel>> Handle(GetAwardImageQuery request, CancellationToken cancellationToken)
    {
        var image = await _images.GetAwardImageAsync(request.Level, request.Colored, cancellationToken);
        return image is null
            ? ServiceResult<CatalogImageModel>.Failure(ResultType.NotFound, ProbesAndBadgesErrors.AwardImageNotFound, "No award image exists for this level.")
            : new ServiceResult<CatalogImageModel>(ResultType.Success, image);
    }
}

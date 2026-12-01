using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.BusinessLogic.Shared.Rules;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Dtos.KurinModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Kurin;

/// <summary>Takes the emblem off; the kurin is shown with its plain placeholder again.</summary>
public sealed record DeleteKurinEmblemCommand(Guid KurinKey) : IRequest<ServiceResult<KurinDto>>;

internal sealed class DeleteKurinEmblemCommandHandler(
    IUnitOfWork unitOfWork,
    IPhotoService photoService,
    IBlobReadLinkService links,
    IBackendCacheService cache,
    IMembershipService memberships)
    : IRequestHandler<DeleteKurinEmblemCommand, ServiceResult<KurinDto>>
{
    public async Task<ServiceResult<KurinDto>> Handle(DeleteKurinEmblemCommand request, CancellationToken cancellationToken)
    {
        var kurin = await unitOfWork.Kurins.GetByKeyAsync(request.KurinKey, cancellationToken);
        if (kurin is null)
        {
            return KurinErrors.NotFound<KurinDto>();
        }

        var oldBlobName = kurin.EmblemBlobName;
        if (string.IsNullOrWhiteSpace(oldBlobName))
        {
            return new ServiceResult<KurinDto>(ResultType.Success, kurin.ToDto(links, await memberships.CountCurrentInKurinAsync(kurin.KurinKey, cancellationToken)));
        }

        kurin.EmblemBlobName = null;
        unitOfWork.Kurins.Update(kurin, cancellationToken);
        if (await unitOfWork.SaveChangesAsync(cancellationToken) <= 0)
        {
            return ServiceResult<KurinDto>.Failure(ResultType.InternalServerError, KurinErrors.KurinSaveFailed, "The kurin was not saved.");
        }

        await photoService.DeletePhotoAsync(oldBlobName, cancellationToken);
        cache.Invalidate(BackendCacheRules.KurinReads);
        return new ServiceResult<KurinDto>(ResultType.Success, kurin.ToDto(links, await memberships.CountCurrentInKurinAsync(kurin.KurinKey, cancellationToken)));
    }
}

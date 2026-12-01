using ProjectK.BusinessLogic.Modules.KurinModule.Models;
using ProjectK.BusinessLogic.Shared.Rules;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Dtos.KurinModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Group;

public sealed class DeleteGroupSilhouetteCommand : IRequest<ServiceResult<GroupDto>>
{
    public Guid GroupKey { get; }

    public DeleteGroupSilhouetteCommand(Guid groupKey)
    {
        GroupKey = groupKey;
    }
}

internal sealed class DeleteGroupSilhouetteCommandHandler(
    IUnitOfWork unitOfWork,
    IPhotoService photoService,
    IBlobReadLinkService links,
    IBackendCacheService cache)
    : IRequestHandler<DeleteGroupSilhouetteCommand, ServiceResult<GroupDto>>
{
    public async Task<ServiceResult<GroupDto>> Handle(DeleteGroupSilhouetteCommand request, CancellationToken cancellationToken)
    {
        var group = await unitOfWork.Groups.GetByKeyAsync(request.GroupKey, cancellationToken);
        if (group == null)
        {
            return KurinErrors.GroupMissing<GroupDto>();
        }

        var oldBlobName = group.SilhouetteBlobName;
        if (string.IsNullOrWhiteSpace(oldBlobName))
        {
            return new ServiceResult<GroupDto>(ResultType.Success, group.ToDto(links));
        }

        group.SilhouetteBlobName = null;
        unitOfWork.Groups.Update(group, cancellationToken);

        var changes = await unitOfWork.SaveChangesAsync(cancellationToken);
        if (changes <= 0)
        {
            return ServiceResult<GroupDto>.Failure(ResultType.InternalServerError, KurinErrors.GroupSaveFailed, "The group was not saved.");
        }

        await photoService.DeletePhotoAsync(oldBlobName, cancellationToken);
        cache.Invalidate(BackendCacheRules.GroupReads);

        return new ServiceResult<GroupDto>(ResultType.Success, group.ToDto(links));
    }
}

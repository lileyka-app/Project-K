using ProjectK.BusinessLogic.Modules.KurinModule.Models;
using ProjectK.BusinessLogic.Shared.Rules;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Dtos.KurinModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Group;

public sealed class UploadGroupSilhouetteCommand : IRequest<ServiceResult<GroupDto>>
{
    public Guid GroupKey { get; }
    public byte[] BlobContent { get; }
    public string BlobFileName { get; }

    public UploadGroupSilhouetteCommand(Guid groupKey, byte[] blobContent, string blobFileName)
    {
        GroupKey = groupKey;
        BlobContent = blobContent;
        BlobFileName = blobFileName;
    }
}

internal sealed class UploadGroupSilhouetteCommandHandler(
    IUnitOfWork unitOfWork,
    IPhotoService photoService,
    IBlobReadLinkService links,
    IBackendCacheService cache)
    : IRequestHandler<UploadGroupSilhouetteCommand, ServiceResult<GroupDto>>
{
    public async Task<ServiceResult<GroupDto>> Handle(UploadGroupSilhouetteCommand request, CancellationToken cancellationToken)
    {
        var group = await unitOfWork.Groups.GetByKeyAsync(request.GroupKey, cancellationToken);
        if (group == null)
        {
            return KurinErrors.GroupMissing<GroupDto>();
        }

        var oldBlobName = group.SilhouetteBlobName;
        PhotoUploadModel upload;

        try
        {
            upload = await photoService.UploadPhotoAsync(
                request.BlobContent,
                request.BlobFileName,
                BlobUploadContextModel.GroupSilhouette,
                cancellationToken);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return ServiceResult<GroupDto>.Failure(
                ResultType.BadRequest,
                KurinErrors.InvalidImageContent,
                "Uploaded file is not a valid image.");
        }

        group.SilhouetteBlobName = upload.BlobName;
        unitOfWork.Groups.Update(group, cancellationToken);

        var changes = await unitOfWork.SaveChangesAsync(cancellationToken);
        if (changes <= 0)
        {
            await photoService.DeletePhotoAsync(upload.BlobName, cancellationToken);
            return ServiceResult<GroupDto>.Failure(ResultType.InternalServerError, KurinErrors.GroupSaveFailed, "The group was not saved.");
        }

        if (!string.IsNullOrWhiteSpace(oldBlobName) && oldBlobName != upload.BlobName)
        {
            await photoService.DeletePhotoAsync(oldBlobName, cancellationToken);
        }

        cache.Invalidate(BackendCacheRules.GroupReads);
        return new ServiceResult<GroupDto>(ResultType.Success, group.ToDto(links));
    }
}

namespace ProjectK.BusinessLogic.Modules.NotificationsModule.Features.Feedback;

/// <summary>
/// One picture for a problem report, stored before the report itself exists so the editor can
/// show it inline. Returns the public URL the report will embed.
/// </summary>
public sealed record UploadFeedbackScreenshotCommand(Stream Content, string FileName) : IRequest<ServiceResult<string>>;

internal sealed class UploadFeedbackScreenshotCommandHandler(
    IPhotoService photoService,
    ICurrentUserContext currentUser)
    : IRequestHandler<UploadFeedbackScreenshotCommand, ServiceResult<string>>
{
    public async Task<ServiceResult<string>> Handle(UploadFeedbackScreenshotCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is null)
        {
            return ServiceResult.Unauthorized(NotificationsErrors.SignInRequired, "Sign in to attach a screenshot.");
        }

        try
        {
            var upload = await photoService.UploadPhotoAsync(
                request.Content,
                request.FileName,
                BlobUploadContextModel.FeedbackScreenshot,
                cancellationToken);

            return upload.Url;
        }
        catch (InvalidOperationException)
        {
            return ServiceResult.BadRequest(NotificationsErrors.InvalidImage, "The uploaded file is not a valid image.");
        }
    }
}

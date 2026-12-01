using ProjectK.BusinessLogic.Modules.NotificationsModule.Services;
using ProjectK.Common.Contracts.NotificationsModule;
using ProjectK.Common.Dtos.NotificationsModule;

namespace ProjectK.BusinessLogic.Modules.NotificationsModule.Features.Notifications;

public sealed record MarkNotificationAsReadCommand(Guid NotificationKey) : IRequest<ServiceResult<AppNotificationDto>>;

internal sealed class MarkNotificationAsReadCommandHandler(
    INotificationService notificationService,
    ICurrentUserContext currentUserContext)
    : IRequestHandler<MarkNotificationAsReadCommand, ServiceResult<AppNotificationDto>>
{
    public async Task<ServiceResult<AppNotificationDto>> Handle(
        MarkNotificationAsReadCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUserContext.UserId.HasValue)
        {
            return ServiceResult<AppNotificationDto>.Failure(ResultType.Unauthorized, NotificationsErrors.Unauthorized, "No one is signed in.");
        }

        var notification = await notificationService.MarkAsReadAsync(
            request.NotificationKey,
            cancellationToken);

        return notification is null
            ? ServiceResult<AppNotificationDto>.Failure(ResultType.NotFound, NotificationsErrors.NotificationNotFound, "The notification was not found.")
            : new ServiceResult<AppNotificationDto>(ResultType.Success, notification);
    }
}

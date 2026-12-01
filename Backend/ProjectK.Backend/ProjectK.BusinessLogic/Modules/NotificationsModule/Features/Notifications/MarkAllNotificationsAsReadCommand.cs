using ProjectK.BusinessLogic.Modules.NotificationsModule.Services;
using ProjectK.Common.Contracts.NotificationsModule;

namespace ProjectK.BusinessLogic.Modules.NotificationsModule.Features.Notifications;

public sealed record MarkAllNotificationsAsReadCommand : IRequest<ServiceResult<int>>;

internal sealed class MarkAllNotificationsAsReadCommandHandler(
    INotificationService notificationService,
    ICurrentUserContext currentUserContext)
    : IRequestHandler<MarkAllNotificationsAsReadCommand, ServiceResult<int>>
{
    public async Task<ServiceResult<int>> Handle(
        MarkAllNotificationsAsReadCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUserContext.UserId.HasValue)
        {
            return ServiceResult<int>.Failure(ResultType.Unauthorized, NotificationsErrors.Unauthorized, "No one is signed in.");
        }

        var count = await notificationService.MarkAllAsReadAsync(cancellationToken);
        return new ServiceResult<int>(ResultType.Success, count);
    }
}

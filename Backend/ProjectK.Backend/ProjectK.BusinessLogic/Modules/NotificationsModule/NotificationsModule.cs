using ProjectK.BusinessLogic.Modules.NotificationsModule.Services;
using ProjectK.Common.Contracts.NotificationsModule;
using ProjectK.Common.Dtos.NotificationsModule;

namespace ProjectK.BusinessLogic.Modules.NotificationsModule;

/// <summary>The door of the bell: forwards to the module's notification service.</summary>
internal sealed class NotificationsModule(INotificationService notifications) : INotificationsModule
{
    public Task NotifyAsync(NotificationRequest request, CancellationToken cancellationToken = default) =>
        notifications.NotifyAsync(request, cancellationToken);

    public Task NotifyManyAsync(IEnumerable<NotificationRequest> requests, CancellationToken cancellationToken = default) =>
        notifications.NotifyManyAsync(requests, cancellationToken);
}

using ProjectK.BusinessLogic.Modules.NotificationsModule.Services;
using ProjectK.Common.Contracts.NotificationsModule;
using ProjectK.Common.Dtos.NotificationsModule;

namespace ProjectK.BusinessLogic.Modules.NotificationsModule;

/// <summary>The door of the bell: forwards to the module's notification service.</summary>
internal sealed class NotificationsModule : INotificationsModule
{
    private readonly INotificationService _notifications;

    public NotificationsModule(INotificationService notifications)
    {
        _notifications = notifications;
    }

    public Task NotifyAsync(NotificationRequest request, CancellationToken cancellationToken = default) =>
        _notifications.NotifyAsync(request, cancellationToken);

    public Task NotifyManyAsync(IEnumerable<NotificationRequest> requests, CancellationToken cancellationToken = default) =>
        _notifications.NotifyManyAsync(requests, cancellationToken);
}

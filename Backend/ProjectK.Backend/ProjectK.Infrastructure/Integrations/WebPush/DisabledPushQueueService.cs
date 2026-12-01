using ProjectK.Common.Contracts.NotificationsModule;
using ProjectK.Common.Dtos.NotificationsModule;

namespace ProjectK.Infrastructure.Integrations.WebPush;

/// <summary>Push is not configured here (no VAPID keys): notifications stay in the app.</summary>
public sealed class DisabledPushQueueService : IPushQueueService
{
    public void Enqueue(AppNotificationDto notification)
    {
        // Nothing to send with.
    }
}

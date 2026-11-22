using ProjectK.Common.Dtos.NotificationsModule;
using ProjectK.Common.Dtos.NotificationsModule.Requests;

namespace ProjectK.Common.Contracts.NotificationsModule;

public interface INotificationService
{
    Task<AppNotificationDto?> NotifyAsync(NotificationRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AppNotificationDto>> NotifyManyAsync(IEnumerable<NotificationRequest> requests, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AppNotificationDto>> GetInboxAsync(NotificationListRequest query, CancellationToken cancellationToken = default);
    Task<int> GetUnreadCountAsync(CancellationToken cancellationToken = default);
    Task<AppNotificationDto?> MarkAsReadAsync(Guid notificationKey, CancellationToken cancellationToken = default);
    Task<int> MarkAllAsReadAsync(CancellationToken cancellationToken = default);
}

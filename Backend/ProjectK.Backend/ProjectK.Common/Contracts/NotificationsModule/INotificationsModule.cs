using ProjectK.Common.Dtos.NotificationsModule;

namespace ProjectK.Common.Contracts.NotificationsModule;

/// <summary>
/// The door of the bell: how another module puts a notification in someone's inbox. A notice is
/// stored with the request's changes and pushed after it commits.
/// </summary>
public interface INotificationsModule
{
    /// <summary>Notifies one person.</summary>
    Task NotifyAsync(NotificationRequest request, CancellationToken cancellationToken = default);

    /// <summary>Notifies several people at once.</summary>
    Task NotifyManyAsync(IEnumerable<NotificationRequest> requests, CancellationToken cancellationToken = default);
}

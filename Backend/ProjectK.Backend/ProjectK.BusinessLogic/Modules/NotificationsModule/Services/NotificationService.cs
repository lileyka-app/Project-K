using ProjectK.BusinessLogic.Modules.NotificationsModule.Features.Notifications;
using ProjectK.Common.Contracts.NotificationsModule;
using ProjectK.Common.Dtos.NotificationsModule;
using ProjectK.Common.Entities.NotificationsModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Rules.KurinModule;

namespace ProjectK.BusinessLogic.Modules.NotificationsModule.Services;

internal interface INotificationService
{
    Task<AppNotificationDto?> NotifyAsync(NotificationRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AppNotificationDto>> NotifyManyAsync(IEnumerable<NotificationRequest> requests, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AppNotificationDto>> GetInboxAsync(NotificationListRequest query, CancellationToken cancellationToken = default);
    Task<int> GetUnreadCountAsync(CancellationToken cancellationToken = default);
    Task<AppNotificationDto?> MarkAsReadAsync(Guid notificationKey, CancellationToken cancellationToken = default);
    Task<int> MarkAllAsReadAsync(CancellationToken cancellationToken = default);

    /// <summary>The accounts of the kurin's Звʼязкові: a request between kurins goes to them and nobody else.</summary>
    Task<IReadOnlyCollection<Guid>> ZvyazkoviAsync(Guid kurinKey, CancellationToken cancellationToken);

    /// <summary>The kurin as a notice names it.</summary>
    Task<string> KurinNameAsync(Guid kurinKey, CancellationToken cancellationToken);
}

internal sealed class NotificationService(
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUserContext,
    IPushQueueService pushQueue)
    : INotificationService
{
    private const int DefaultTake = 50;
    private const int MaxTake = 100;

    public async Task<AppNotificationDto?> NotifyAsync(NotificationRequest request, CancellationToken cancellationToken = default)
    {
        if (request.RecipientUserKey == Guid.Empty)
        {
            return null;
        }

        var now = DateTime.UtcNow;
        var deduplicationKey = Normalize(request.DeduplicationKey, 300);

        AppNotification? notification = null;
        if (!string.IsNullOrWhiteSpace(deduplicationKey))
        {
            notification = await unitOfWork.AppNotifications.GetUnreadByDeduplicationKeyAsync(
                request.RecipientUserKey,
                deduplicationKey,
                now,
                cancellationToken);
        }

        var isNew = notification is null;
        if (notification is null)
        {
            notification = new AppNotification
            {
                RecipientUserKey = request.RecipientUserKey,
                CreatedAtUtc = now,
                CreatedDate = now
            };

            unitOfWork.AppNotifications.Create(notification, cancellationToken);
        }

        ApplyRequest(notification, request, now, deduplicationKey);

        var changes = await unitOfWork.SaveChangesAsync(cancellationToken);
        if (changes <= 0)
        {
            return null;
        }

        var saved = notification.ToDto();
        // Only a new entry reaches the phone: a repeat folded into an unread one must not buzz again.
        if (isNew)
        {
            pushQueue.Enqueue(saved);
        }

        return saved;
    }

    public async Task<IReadOnlyList<AppNotificationDto>> NotifyManyAsync(
        IEnumerable<NotificationRequest> requests,
        CancellationToken cancellationToken = default)
    {
        var responses = new List<AppNotificationDto>();
        foreach (var request in requests)
        {
            var response = await NotifyAsync(request, cancellationToken);
            if (response is not null)
            {
                responses.Add(response);
            }
        }

        return responses;
    }

    public async Task<IReadOnlyList<AppNotificationDto>> GetInboxAsync(
        NotificationListRequest query,
        CancellationToken cancellationToken = default)
    {
        if (!currentUserContext.UserId.HasValue)
        {
            return [];
        }

        var take = NormalizeTake(query.Take);
        var notifications = await unitOfWork.AppNotifications.GetInboxAsync(
            currentUserContext.UserId.Value,
            query.UnreadOnly,
            take,
            DateTime.UtcNow,
            cancellationToken);

        return notifications.Select(notification => notification.ToDto()).ToList();
    }

    public async Task<int> GetUnreadCountAsync(CancellationToken cancellationToken = default)
    {
        if (!currentUserContext.UserId.HasValue)
        {
            return 0;
        }

        return await unitOfWork.AppNotifications.GetUnreadCountAsync(
            currentUserContext.UserId.Value,
            DateTime.UtcNow,
            cancellationToken);
    }

    public async Task<AppNotificationDto?> MarkAsReadAsync(Guid notificationKey, CancellationToken cancellationToken = default)
    {
        if (!currentUserContext.UserId.HasValue)
        {
            return null;
        }

        var notification = await unitOfWork.AppNotifications.GetByRecipientAndKeyAsync(
            currentUserContext.UserId.Value,
            notificationKey,
            cancellationToken);

        if (notification is null)
        {
            return null;
        }

        if (!notification.ReadAtUtc.HasValue)
        {
            var now = DateTime.UtcNow;
            notification.ReadAtUtc = now;
            notification.UpdatedDate = now;
            unitOfWork.AppNotifications.Update(notification, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return notification.ToDto();
    }

    public async Task<int> MarkAllAsReadAsync(CancellationToken cancellationToken = default)
    {
        if (!currentUserContext.UserId.HasValue)
        {
            return 0;
        }

        return await unitOfWork.AppNotifications.MarkAllAsReadAsync(
            currentUserContext.UserId.Value,
            DateTime.UtcNow,
            cancellationToken);
    }

    private static void ApplyRequest(
        AppNotification notification,
        NotificationRequest request,
        DateTime now,
        string? deduplicationKey)
    {
        notification.Type = request.Type;
        notification.Severity = request.Severity;
        notification.Title = NormalizeRequired(request.Title, 200);
        notification.Body = NormalizeRequired(request.Body, 1000);
        notification.EntityType = Normalize(request.EntityType, 100);
        notification.EntityKey = request.EntityKey;
        notification.Route = Normalize(request.Route, 1000);
        notification.PayloadJson = Normalize(request.PayloadJson, 2000);
        notification.ActorUserKey = request.ActorUserKey;
        notification.DeduplicationKey = deduplicationKey;
        notification.ExpiresAtUtc = request.ExpiresAtUtc;
        notification.CreatedAtUtc = now;
        notification.UpdatedDate = now;
    }

    private static int NormalizeTake(int take)
    {
        if (take <= 0)
        {
            return DefaultTake;
        }

        return Math.Min(take, MaxTake);
    }

    private static string NormalizeRequired(string value, int maxLength)
    {
        var normalized = Normalize(value, maxLength);
        return string.IsNullOrWhiteSpace(normalized) ? "-" : normalized;
    }

    private static string? Normalize(string? value, int maxLength)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return null;
        }

        return trimmed.Length <= maxLength
            ? trimmed
            : trimmed[..maxLength];
    }

    /// <summary>The accounts of the kurin's Звʼязкові.</summary>
    public async Task<IReadOnlyCollection<Guid>> ZvyazkoviAsync(Guid kurinKey, CancellationToken cancellationToken)
    {
        var office = new OfficeModel(LeadershipType.KV, OfficeRole.Zvyazkovyi);
        return (await unitOfWork.Leaderships.GetOfficeHoldersAsync(kurinKey, LeadershipType.KV, cancellationToken))
            .Where(holder => holder.UserKey.HasValue && holder.Office == office)
            .Select(holder => holder.UserKey!.Value)
            .Distinct()
            .ToList();
    }

    /// <summary>The kurin as a notice names it.</summary>
    public async Task<string> KurinNameAsync(Guid kurinKey, CancellationToken cancellationToken)
    {
        var kurin = await unitOfWork.Kurins.GetByKeyAsync(kurinKey, cancellationToken);
        return kurin is null ? "інший курінь" : KurinUladRules.InText(kurin);
    }
}

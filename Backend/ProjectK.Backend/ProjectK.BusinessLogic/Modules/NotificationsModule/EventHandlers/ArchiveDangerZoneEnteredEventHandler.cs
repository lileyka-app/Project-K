using Microsoft.Extensions.Logging;
using ProjectK.BusinessLogic.Modules.NotificationsModule.Services;
using ProjectK.BusinessLogic.Shared.Models;
using ProjectK.Common.Contracts.NotificationsModule;
using ProjectK.Common.Dtos.NotificationsModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.NotificationsModule;
using ProjectK.Common.Events.KurinModule;
using ProjectK.Common.Models.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.NotificationsModule.EventHandlers;

/// <summary>
/// The danger zone of the archive reaches the other Звʼязкові and the курінний: records are about
/// to go for good, and they are the ones who would want to know who did it.
/// </summary>
internal sealed partial class ArchiveDangerZoneEnteredEventHandler(
    INotificationService notifications,
    IUnitOfWork unitOfWork,
    ILogger<ArchiveDangerZoneEnteredEventHandler> logger)
    : INotificationHandler<DomainEventNotification<ArchiveDangerZoneEntered>>
{
    public async Task Handle(DomainEventNotification<ArchiveDangerZoneEntered> notification, CancellationToken cancellationToken)
    {
        var raised = notification.Event;
        try
        {
            await NotifyAsync(raised, cancellationToken);
        }
        catch (Exception exception)
        {
            LogDangerZoneOpenedInKurinBut(logger, exception, raised.KurinKey);
        }
    }

    private async Task NotifyAsync(ArchiveDangerZoneEntered raised, CancellationToken cancellationToken)
    {
        var zvyazkovyi = new OfficeModel(LeadershipType.KV, OfficeRole.Zvyazkovyi);
        var kurinnyi = new OfficeModel(LeadershipType.Kurin, OfficeRole.Kurinnuy);
        var holders = (await unitOfWork.Leaderships.GetOfficeHoldersAsync(raised.KurinKey, LeadershipType.KV, cancellationToken))
            .Where(holder => holder.Office == zvyazkovyi)
            .Concat((await unitOfWork.Leaderships.GetOfficeHoldersAsync(raised.KurinKey, LeadershipType.Kurin, cancellationToken))
                .Where(holder => holder.Office == kurinnyi));
        // Only who stands in the kurin now: an office row of someone who left is history, not a seat.
        var standing = (await unitOfWork.Memberships.GetAccountKeysInKurinAsync(raised.KurinKey, cancellationToken)).ToHashSet();
        var recipients = holders
            .Select(holder => holder.UserKey)
            .OfType<Guid>()
            .Where(userKey => userKey != raised.ActorUserKey && standing.Contains(userKey))
            .Distinct()
            .ToList();
        if (recipients.Count == 0)
        {
            return;
        }

        var at = DateTime.UtcNow;
        await notifications.NotifyManyAsync(
            recipients.Select(userKey => new NotificationRequest
            {
                RecipientUserKey = userKey,
                Type = AppNotificationType.ArchiveDangerZoneEntered,
                Severity = AppNotificationSeverity.Warn,
                Title = "Небезпечний режим архіву",
                Body = string.IsNullOrWhiteSpace(raised.ActorName) ? "Увімкнено небезпечний режим." : $"Увімкнено небезпечний режим: {raised.ActorName}.",
                EntityType = "KurinArchive",
                EntityKey = raised.KurinKey,
                Route = $"/kurin/{raised.KurinKey}/journal",
                ActorUserKey = raised.ActorUserKey,
                DeduplicationKey = $"archive-danger:{raised.KurinKey}:{raised.ActorUserKey}:{at:yyyyMMddHHmm}"
            }),
            cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Danger zone opened in kurin {KurinKey}, but its leadership could not be told")]
    private static partial void LogDangerZoneOpenedInKurinBut(ILogger logger, Exception exception, Guid kurinKey);
}

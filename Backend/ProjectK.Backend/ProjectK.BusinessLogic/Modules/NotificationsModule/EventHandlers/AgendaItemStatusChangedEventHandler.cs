using ProjectK.BusinessLogic.Modules.NotificationsModule.Rules;
using ProjectK.BusinessLogic.Modules.NotificationsModule.Services;
using ProjectK.BusinessLogic.Shared.Models;
using ProjectK.Common.Contracts.NotificationsModule;
using ProjectK.Common.Dtos.NotificationsModule;
using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Enums.NotificationsModule;
using ProjectK.Common.Events.AgendaModule;

namespace ProjectK.BusinessLogic.Modules.NotificationsModule.EventHandlers;

internal sealed class AgendaItemStatusChangedEventHandler(INotificationService notifications)
    : INotificationHandler<DomainEventNotification<AgendaItemStatusChanged>>
{
    public Task Handle(DomainEventNotification<AgendaItemStatusChanged> notification, CancellationToken cancellationToken)
    {
        var raised = notification.Event;

        return notifications.NotifyAsync(
            new NotificationRequest
            {
                RecipientUserKey = raised.CreatorUserKey,
                Type = AppNotificationType.AgendaItemStatusChanged,
                Severity = raised.Status == AgendaItemStatus.Done
                    ? AppNotificationSeverity.Success
                    : AppNotificationSeverity.Info,
                Title = "Статус задачі змінено",
                Body = raised.Title,
                EntityType = "AgendaItem",
                EntityKey = raised.AgendaItemKey,
                Route = NotificationRules.RouteFor(raised.Kind, raised.KurinKey),
                ActorUserKey = raised.ActorUserKey,
                DeduplicationKey = $"agenda-status:{raised.AgendaItemKey}"
            },
            cancellationToken);
    }
}

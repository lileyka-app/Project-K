using ProjectK.BusinessLogic.Modules.NotificationsModule.Rules;
using ProjectK.BusinessLogic.Modules.NotificationsModule.Services;
using ProjectK.BusinessLogic.Shared.Models;
using ProjectK.Common.Contracts.NotificationsModule;
using ProjectK.Common.Dtos.NotificationsModule;
using ProjectK.Common.Enums.NotificationsModule;
using ProjectK.Common.Events.AgendaModule;

namespace ProjectK.BusinessLogic.Modules.NotificationsModule.EventHandlers;

internal sealed class AgendaItemChangedEventHandler(INotificationService notifications)
    : INotificationHandler<DomainEventNotification<AgendaItemChanged>>
{
    public async Task Handle(DomainEventNotification<AgendaItemChanged> notification, CancellationToken cancellationToken)
    {
        var raised = notification.Event;
        if (raised.RecipientUserKeys.Count == 0)
        {
            return;
        }

        await notifications.NotifyManyAsync(
            raised.RecipientUserKeys.Select(userKey => new NotificationRequest
            {
                RecipientUserKey = userKey,
                Type = AppNotificationType.AgendaItemUpdated,
                Severity = AppNotificationSeverity.Info,
                Title = "Оновлено призначення",
                Body = raised.Title,
                EntityType = "AgendaItem",
                EntityKey = raised.AgendaItemKey,
                Route = NotificationRules.RouteFor(raised.Kind, raised.KurinKey),
                ActorUserKey = raised.ActorUserKey,
                DeduplicationKey = $"agenda-updated:{raised.AgendaItemKey}:{userKey}"
            }),
            cancellationToken);
    }
}

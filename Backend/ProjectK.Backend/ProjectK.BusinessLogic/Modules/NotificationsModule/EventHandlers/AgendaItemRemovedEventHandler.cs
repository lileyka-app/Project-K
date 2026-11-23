using MediatR;
using ProjectK.BusinessLogic.Modules.NotificationsModule.Rules;
using ProjectK.BusinessLogic.Modules.NotificationsModule.Services;
using ProjectK.BusinessLogic.Services.Events;
using ProjectK.Common.Contracts.NotificationsModule;
using ProjectK.Common.Dtos.NotificationsModule;
using ProjectK.Common.Enums.NotificationsModule;
using ProjectK.Common.Events.AgendaModule;

namespace ProjectK.BusinessLogic.Modules.NotificationsModule.EventHandlers;

internal sealed class AgendaItemRemovedEventHandler
    : INotificationHandler<DomainEventNotification<AgendaItemRemoved>>
{
    private readonly INotificationService _notifications;

    public AgendaItemRemovedEventHandler(INotificationService notifications)
    {
        _notifications = notifications;
    }

    public async Task Handle(DomainEventNotification<AgendaItemRemoved> notification, CancellationToken cancellationToken)
    {
        var raised = notification.Event;
        if (raised.RecipientUserKeys.Count == 0)
        {
            return;
        }

        await _notifications.NotifyManyAsync(
            raised.RecipientUserKeys.Select(userKey => new NotificationRequest
            {
                RecipientUserKey = userKey,
                Type = AppNotificationType.AgendaItemDeleted,
                Severity = AppNotificationSeverity.Warn,
                Title = $"{AgendaNotificationRules.KindWord(raised.Kind)} видалено",
                Body = raised.Title,
                EntityType = "AgendaItem",
                EntityKey = raised.AgendaItemKey,
                Route = AgendaNotificationRules.RouteFor(raised.Kind, raised.KurinKey),
                ActorUserKey = raised.ActorUserKey,
                DeduplicationKey = $"agenda-deleted:{raised.AgendaItemKey}:{userKey}"
            }),
            cancellationToken);
    }
}

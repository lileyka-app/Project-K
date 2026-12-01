using ProjectK.BusinessLogic.Modules.NotificationsModule.Services;
using ProjectK.BusinessLogic.Shared.Models;
using ProjectK.Common.Contracts.NotificationsModule;
using ProjectK.Common.Dtos.NotificationsModule;
using ProjectK.Common.Enums.NotificationsModule;
using ProjectK.Common.Events.MemberModule;

namespace ProjectK.BusinessLogic.Modules.NotificationsModule.EventHandlers;

internal sealed class MemberAwardReviewedEventHandler(INotificationService notifications)
    : INotificationHandler<DomainEventNotification<MemberAwardReviewed>>
{
    public Task Handle(DomainEventNotification<MemberAwardReviewed> notification, CancellationToken cancellationToken)
    {
        var raised = notification.Event;
        return notifications.NotifyAsync(
            new NotificationRequest
            {
                RecipientUserKey = raised.MemberUserKey,
                Type = AppNotificationType.MemberAwardReviewed,
                Severity = raised.IsApproved ? AppNotificationSeverity.Success : AppNotificationSeverity.Warn,
                Title = raised.IsApproved ? "Відзначення затверджено" : "Відзначення не затверджено",
                Body = raised.IsApproved
                    ? "Твоє відзначення затверджено."
                    : "Твоє відзначення не затверджено. Переглянь зауваження.",
                EntityType = "MemberAward",
                EntityKey = raised.MemberAwardKey,
                Route = $"/member/{raised.MemberKey}",
                ActorUserKey = raised.ActorUserKey,
                DeduplicationKey = $"award-review:{raised.MemberAwardKey}"
            },
            cancellationToken);
    }
}

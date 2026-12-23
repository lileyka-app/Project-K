using Microsoft.Extensions.Logging;
using ProjectK.BusinessLogic.Modules.NotificationsModule.Services;
using ProjectK.BusinessLogic.Shared.Models;
using ProjectK.Common.Contracts.NotificationsModule;
using ProjectK.Common.Dtos.NotificationsModule;
using ProjectK.Common.Enums.NotificationsModule;
using ProjectK.Common.Events.KurinModule;

namespace ProjectK.BusinessLogic.Modules.NotificationsModule.EventHandlers;

/// <summary>
/// The one who sent the request hears how it was settled. Runs after the decision is saved, so a
/// failed notification must not turn an applied decision into an error for the administrator.
/// </summary>
internal sealed partial class UladChangeReviewedEventHandler(
    INotificationService notifications,
    ILogger<UladChangeReviewedEventHandler> logger)
    : INotificationHandler<DomainEventNotification<UladChangeReviewed>>
{
    public async Task Handle(DomainEventNotification<UladChangeReviewed> notification, CancellationToken cancellationToken)
    {
        var raised = notification.Event;
        try
        {
            await Notify(raised, cancellationToken);
        }
        catch (Exception exception)
        {
            LogKurinBranchRequestSettledButThe(logger, exception, raised.KurinBranchRequestKey);
        }
    }

    private Task Notify(UladChangeReviewed raised, CancellationToken cancellationToken)
        => notifications.NotifyAsync(
            new NotificationRequest
            {
                RecipientUserKey = raised.RequesterUserKey,
                Type = AppNotificationType.KurinBranchRequestReviewed,
                Severity = raised.Approved ? AppNotificationSeverity.Success : AppNotificationSeverity.Info,
                Title = raised.Approved ? "Улади й числа змінено" : "Запит на улади й числа відхилено",
                Body = raised.Branches,
                EntityType = "KurinBranchRequest",
                EntityKey = raised.KurinBranchRequestKey,
                Route = $"/kurin/{raised.KurinKey}/settings",
                ActorUserKey = raised.ActorUserKey,
                DeduplicationKey = $"kurin-branch-request-reviewed:{raised.KurinBranchRequestKey}"
            },
            cancellationToken);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Kurin branch request {RequestKey} settled, but the requester could not be told")]
    private static partial void LogKurinBranchRequestSettledButThe(ILogger logger, Exception exception, Guid requestKey);
}

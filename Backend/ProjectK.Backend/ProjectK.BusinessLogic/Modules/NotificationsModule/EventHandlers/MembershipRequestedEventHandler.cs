using MediatR;
using ProjectK.BusinessLogic.Modules.NotificationsModule.Rules;
using ProjectK.BusinessLogic.Modules.NotificationsModule.Services;
using ProjectK.BusinessLogic.Services.Events;
using ProjectK.Common.Contracts.NotificationsModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.NotificationsModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.NotificationsModule;
using ProjectK.Common.Events.KurinModule;

namespace ProjectK.BusinessLogic.Modules.NotificationsModule.EventHandlers;

/// <summary>A new request reaches whoever answers it: the Звʼязковий of the person's kurin, or the person.</summary>
internal sealed class MembershipRequestedEventHandler : INotificationHandler<DomainEventNotification<MembershipRequested>>
{
    private readonly INotificationService _notifications;
    private readonly MembershipRequestNoticeService _notices;

    public MembershipRequestedEventHandler(INotificationService notifications, MembershipRequestNoticeService notices)
    {
        _notifications = notifications;
        _notices = notices;
    }

    public async Task Handle(DomainEventNotification<MembershipRequested> notification, CancellationToken cancellationToken)
    {
        var raised = notification.Event;
        var asking = await _notices.KurinAsync(raised.ToKurinKey, cancellationToken);
        if (raised.FromKurinKey is not { } fromKurinKey)
        {
            if (raised.MemberUserKey is { } person)
            {
                await _notifications.NotifyAsync(new NotificationRequest
                {
                    RecipientUserKey = person,
                    Type = AppNotificationType.MembershipRequested,
                    Severity = AppNotificationSeverity.Warn,
                    Title = "Запрошення до куреня",
                    Body = $"{asking} запрошує тебе до себе.",
                    EntityType = "MembershipRequest",
                    EntityKey = raised.MembershipRequestKey,
                    Route = MembershipRequestNoticeRules.PersonRoute,
                    ActorUserKey = raised.ActorUserKey,
                    DeduplicationKey = $"membership-request:{raised.MembershipRequestKey}"
                }, cancellationToken);
            }

            return;
        }

        var body = raised.Kind == MembershipRequestKind.Transfer
            ? $"{asking} просить перевести до себе: {raised.MemberName}."
            : $"{asking} просить прийняти ще й до себе: {raised.MemberName}.";

        await _notifications.NotifyManyAsync(
            (await _notices.ZvyazkoviAsync(fromKurinKey, cancellationToken))
            .Select(userKey => new NotificationRequest
            {
                RecipientUserKey = userKey,
                Type = AppNotificationType.MembershipRequested,
                Severity = AppNotificationSeverity.Warn,
                Title = "Запит на перехід",
                Body = body,
                EntityType = "MembershipRequest",
                EntityKey = raised.MembershipRequestKey,
                Route = MembershipRequestNoticeRules.Route,
                ActorUserKey = raised.ActorUserKey,
                DeduplicationKey = $"membership-request:{raised.MembershipRequestKey}"
            }),
            cancellationToken);
    }
}

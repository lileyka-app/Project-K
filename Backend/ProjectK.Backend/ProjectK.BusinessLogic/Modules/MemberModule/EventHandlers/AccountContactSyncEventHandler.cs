using ProjectK.BusinessLogic.Shared.Models;
using ProjectK.Common.Events.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.MemberModule.EventHandlers;

/// <summary>
/// Carries a contact change from the account to the member linked to it, and commits it. Does nothing
/// when the account has no member. The account is the source of truth for contact details.
/// </summary>
internal sealed class AccountContactSyncEventHandler(IUnitOfWork unitOfWork) :
    INotificationHandler<DomainEventNotification<AccountEmailChanged>>,
    INotificationHandler<DomainEventNotification<AccountPhoneChanged>>
{
    public async Task Handle(DomainEventNotification<AccountEmailChanged> notification, CancellationToken cancellationToken)
    {
        var member = await unitOfWork.Members.GetTrackedByUserKeyAsync(notification.Event.UserKey, cancellationToken);
        if (member is null)
        {
            return;
        }

        member.Email = notification.Event.Email;
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task Handle(DomainEventNotification<AccountPhoneChanged> notification, CancellationToken cancellationToken)
    {
        var member = await unitOfWork.Members.GetTrackedByUserKeyAsync(notification.Event.UserKey, cancellationToken);
        if (member is null)
        {
            return;
        }

        member.PhoneNumber = notification.Event.PhoneNumber;
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

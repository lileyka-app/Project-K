using ProjectK.BusinessLogic.Shared.Models;
using ProjectK.Common.Events.MemberModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.EventHandlers;

/// <summary>
/// Keeps the account key on a person's current memberships equal to the one on their record. The
/// copy is what lets an access decision be made from membership alone; if it went stale, someone
/// invited today would be treated as belonging to no kurin at all.
/// </summary>
internal sealed class MembershipAccountSyncEventHandler(
    IUnitOfWork unitOfWork)
    : INotificationHandler<DomainEventNotification<MemberAccountLinked>>
{
    public Task Handle(DomainEventNotification<MemberAccountLinked> notification, CancellationToken cancellationToken)
        => unitOfWork.Memberships.SyncAccountAsync(
            notification.Event.MemberKey,
            notification.Event.UserKey,
            cancellationToken);
}

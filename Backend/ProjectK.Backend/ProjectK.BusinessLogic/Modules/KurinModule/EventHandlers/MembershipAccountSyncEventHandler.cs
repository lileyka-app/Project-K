using MediatR;
using ProjectK.BusinessLogic.Services.Events;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Events.MemberModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.EventHandlers;

/// <summary>
/// Keeps the account key on a person's current memberships equal to the one on their record. The
/// copy is what lets an access decision be made from membership alone; if it went stale, someone
/// invited today would be treated as belonging to no kurin at all.
/// </summary>
internal sealed class MembershipAccountSyncEventHandler : INotificationHandler<DomainEventNotification<MemberAccountLinked>>
{
    private readonly IUnitOfWork _unitOfWork;

    public MembershipAccountSyncEventHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public Task Handle(DomainEventNotification<MemberAccountLinked> notification, CancellationToken cancellationToken)
        => _unitOfWork.Memberships.SyncAccountAsync(
            notification.Event.MemberKey,
            notification.Event.UserKey,
            cancellationToken);
}

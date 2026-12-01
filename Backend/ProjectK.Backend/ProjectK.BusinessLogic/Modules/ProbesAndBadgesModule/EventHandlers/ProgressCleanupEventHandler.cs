using ProjectK.BusinessLogic.Shared.Models;
using ProjectK.Common.Events.MemberModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.EventHandlers;

/// <summary>
/// Clears the progress of people who no longer exist. Nothing in the database cascades it — the rows
/// point at a member by key alone — so the module that owns them listens for the departure instead of
/// being asked by whoever did the removing.
/// </summary>
internal sealed class ProgressCleanupEventHandler(
    IUnitOfWork unitOfWork)
    : INotificationHandler<DomainEventNotification<MembersRemoved>>
{
    public async Task Handle(DomainEventNotification<MembersRemoved> notification, CancellationToken cancellationToken)
    {
        var memberKeys = notification.Event.MemberKeys;
        if (memberKeys.Count == 0)
        {
            return;
        }

        await unitOfWork.ProbeProgresses.DeleteForMembersAsync(memberKeys, cancellationToken);
        await unitOfWork.ProbePointProgresses.DeleteForMembersAsync(memberKeys, cancellationToken);
        await unitOfWork.BadgeProgresses.DeleteForMembersAsync(memberKeys, cancellationToken);
        await unitOfWork.ProbeProjects.DeleteForMembersAsync(memberKeys, cancellationToken);
    }
}

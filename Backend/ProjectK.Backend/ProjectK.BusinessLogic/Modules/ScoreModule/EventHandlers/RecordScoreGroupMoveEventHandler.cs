using ProjectK.BusinessLogic.Shared.Models;
using ProjectK.Common.Contracts.ScoreModule;
using ProjectK.Common.Entities.ScoreModule;
using ProjectK.Common.Events.KurinModule;

namespace ProjectK.BusinessLogic.Modules.ScoreModule.EventHandlers;

/// <summary>
/// Writes the move down before the membership forgets the old гурток, so the points earned there stay
/// there. Not saved here: the move commits with the command that made it, or not at all.
/// </summary>
internal sealed class RecordScoreGroupMoveEventHandler(IUnitOfWork score, TimeProvider time)
    : INotificationHandler<DomainEventNotification<MembershipMovedToGroup>>
{
    public Task Handle(DomainEventNotification<MembershipMovedToGroup> notification, CancellationToken cancellationToken)
    {
        var moved = notification.Event;
        if (moved.FromGroupKey != moved.ToGroupKey)
        {
            score.ScoreGroupMoves.Create(new ScoreGroupMove
            {
                KurinKey = moved.KurinKey,
                MembershipKey = moved.MembershipKey,
                FromGroupKey = moved.FromGroupKey,
                ToGroupKey = moved.ToGroupKey,
                MovedAtUtc = time.GetUtcNow().UtcDateTime
            }, cancellationToken);
        }

        return Task.CompletedTask;
    }
}

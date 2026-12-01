using ProjectK.BusinessLogic.Modules.AgendaModule.Services;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.NotificationsModule;
using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Rules.AgendaModule;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Features.Agenda;

/// <summary>
/// A drag on the board or a tick on the dashboard: moves what is the viewer's own on the task — their
/// part, or the shared targets they answer for (<see cref="AgendaCompletionRules.BoardMove"/>).
/// </summary>
public sealed record ChangeAgendaItemStatusCommand(Guid AgendaItemKey, AgendaItemStatus Status)
    : IRequest<ServiceResult<Unit>>;

internal sealed class ChangeAgendaItemStatusCommandHandler(
    IUnitOfWork uow,
    IAgendaAccessService access,
    ICurrentUserContext currentUser,
    TimeProvider time,
    AgendaStatusService statuses,
    AgendaRosterService roster)
    : IRequestHandler<ChangeAgendaItemStatusCommand, ServiceResult<Unit>>
{
    private readonly AgendaRosterService _roster = roster;

    public async Task<ServiceResult<Unit>> Handle(ChangeAgendaItemStatusCommand request, CancellationToken cancellationToken)
    {
        var item = await uow.AgendaItems.GetByKeyWithAssignmentsAsync(request.AgendaItemKey, cancellationToken);
        if (item is null)
        {
            return AgendaErrors.NotFound<Unit>();
        }

        var viewer = await access.BuildViewerAsync(item.KurinKey, cancellationToken);
        if (viewer.KurinKey != currentUser.KurinKey)
        {
            return AgendaErrors.OtherKurin<Unit>();
        }

        var actor = viewer.ViewerUserKey ?? Guid.Empty;
        var before = item.Status;
        var now = time.GetUtcNow().UtcDateTime;

        // An item without targets has no parts; its author and the whole kurin move it as one.
        if (item.Assignments.Count == 0)
        {
            if (!AgendaAccessService.CanManage(item, viewer))
            {
                return Forbidden();
            }

            AgendaCompletionRules.SetItemStatus(item, request.Status, now);
            item.UpdatedDate = now;
            await statuses.RecordAsync(item, item.Title, null, null, request.Status, before, cancellationToken);
        }
        else
        {
            var moves = AgendaCompletionRules.BoardMove(item, viewer);
            if (moves.Count == 0)
            {
                return Forbidden();
            }

            var movedFrom = AgendaCompletionRules.StatusOf(moves[0]);
            var roster = await _roster.LoadAsync(item.KurinKey, [item], cancellationToken);
            foreach (var part in moves)
            {
                statuses.Apply(item, part, request.Status, actor, roster, now);
            }

            var whosePart = moves.Count == 1 ? moves[0].MemberKey : null;
            await statuses.RecordAsync(item, item.Title, whosePart, movedFrom, request.Status, before, cancellationToken);
        }

        // The item is tracked (loaded with assignments), so the change is persisted without an explicit
        // Update() — which would re-mark the client-keyed assignments and fight change tracking.
        await uow.SaveChangesAsync(cancellationToken);

        if (item.Status != before)
        {
            await statuses.PublishAsync(item, actor, cancellationToken);
        }

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }

    private static ServiceResult<Unit> Forbidden() =>
        ServiceResult<Unit>.Failure(ResultType.Forbidden, AgendaErrors.AgendaStatusForbidden, "Nothing on this task is yours to move.");
}

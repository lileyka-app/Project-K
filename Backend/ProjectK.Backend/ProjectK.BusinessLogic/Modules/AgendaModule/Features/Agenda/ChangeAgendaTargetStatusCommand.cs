using ProjectK.BusinessLogic.Modules.AgendaModule.Services;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.NotificationsModule;
using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Models.AgendaModule;
using ProjectK.Common.Rules.AgendaModule;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Features.Agenda;

/// <summary>
/// Moves one named part from the task's dialog: a target's shared state, or — with
/// <see cref="MemberKey"/> — one person's part of a target done «кожному окремо», which is how a
/// гуртковий marks the youth who handed the вкладка over in cash.
/// </summary>
public sealed record ChangeAgendaTargetStatusCommand(Guid AgendaItemKey, Guid AgendaAssignmentKey, AgendaItemStatus Status, Guid? MemberKey)
    : IRequest<ServiceResult<Unit>>;

internal sealed class ChangeAgendaTargetStatusCommandHandler(
    IUnitOfWork uow,
    IAgendaAccessService access,
    ICurrentUserContext currentUser,
    TimeProvider time,
    AgendaStatusService statuses,
    AgendaNameService targetNames,
    AgendaRosterService roster)
    : IRequestHandler<ChangeAgendaTargetStatusCommand, ServiceResult<Unit>>
{
    private readonly AgendaRosterService _roster = roster;

    public async Task<ServiceResult<Unit>> Handle(ChangeAgendaTargetStatusCommand request, CancellationToken cancellationToken)
    {
        var item = await uow.AgendaItems.GetByKeyWithAssignmentsAsync(request.AgendaItemKey, cancellationToken);
        var assignment = item?.Assignments.FirstOrDefault(a => a.AgendaAssignmentKey == request.AgendaAssignmentKey);
        if (item is null || assignment is null)
        {
            return ServiceResult<Unit>.Failure(ResultType.NotFound, AgendaErrors.AgendaNotFound, "Agenda item or target was not found.");
        }

        var viewer = await access.BuildViewerAsync(item.KurinKey, cancellationToken);
        if (viewer.KurinKey != currentUser.KurinKey)
        {
            return AgendaErrors.OtherKurin<Unit>();
        }

        var perMember = AgendaCompletionRules.ModeOf(assignment) == AgendaCompletionMode.PerMember;
        if (perMember != request.MemberKey.HasValue)
        {
            return ServiceResult<Unit>.Failure(ResultType.BadRequest, AgendaErrors.AgendaPartMismatch,
                perMember ? "This target is done by each person; name whose part moves." : "This target has one state; no person is named.");
        }

        var roster = await _roster.LoadAsync(item.KurinKey, [item], cancellationToken);
        if (request.MemberKey is { } memberKey)
        {
            if (!roster.MembersIn(assignment).Contains(memberKey))
            {
                return ServiceResult<Unit>.Failure(ResultType.BadRequest, AgendaErrors.AgendaNotInTarget, "That person is not in this target.");
            }

            if (!AgendaCompletionRules.CanMovePart(item, assignment, viewer, memberKey))
            {
                return Forbidden();
            }
        }
        else if (!AgendaCompletionRules.CanMoveTarget(item, assignment, viewer))
        {
            return Forbidden();
        }

        var before = item.Status;
        var actor = viewer.ViewerUserKey ?? Guid.Empty;
        var part = new AgendaAssignmentPartModel(assignment, request.MemberKey);
        var movedFrom = AgendaCompletionRules.StatusOf(part);
        statuses.Apply(item, part, request.Status, actor, roster, time.GetUtcNow().UtcDateTime);

        // A person's part names the person; a shared target is named in the label instead.
        var label = item.Title;
        if (request.MemberKey is null)
        {
            (AgendaTargetType, Guid)[] target = [(assignment.TargetType, assignment.TargetKey)];
            var names = await targetNames.LoadAsync(item.KurinKey, target, cancellationToken);
            label = $"{item.Title} — {names.Describe(target)}";
        }

        await statuses.RecordAsync(item, label, request.MemberKey, movedFrom, request.Status, before, cancellationToken);
        await uow.SaveChangesAsync(cancellationToken);

        if (item.Status != before)
        {
            await statuses.PublishAsync(item, actor, cancellationToken);
        }

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }

    private static ServiceResult<Unit> Forbidden() =>
        ServiceResult<Unit>.Failure(ResultType.Forbidden, AgendaErrors.AgendaStatusForbidden, "This part of the task is not yours to move.");
}

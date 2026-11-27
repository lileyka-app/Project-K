using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.AgendaModule;
using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Events.AgendaModule;
using ProjectK.Common.Models.AgendaModule;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Rules.AgendaModule;
using ProjectK.Common.Rules.JournalModule;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Services;

/// <summary>
/// Writes one move — a whole target or one person's part — and re-derives what it adds up to, so the
/// target's and the task's stored states never lag behind the part that moved.
/// </summary>
internal sealed class AgendaStatusService
{
    private readonly IUnitOfWork _uow;
    private readonly IJournalModule _audit;
    private readonly IDomainEventPublisher _events;

    public AgendaStatusService(IUnitOfWork uow, IJournalModule audit, IDomainEventPublisher events)
    {
        _uow = uow;
        _audit = audit;
        _events = events;
    }

    public void Apply(
        AgendaItem item,
        AgendaAssignmentPartModel part,
        AgendaItemStatus status,
        Guid actorUserKey,
        AgendaRosterModel roster,
        DateTime nowUtc)
    {
        var assignment = part.Assignment;
        if (part.MemberKey is { } memberKey)
        {
            var progress = assignment.Progress.FirstOrDefault(p => p.MemberKey == memberKey);
            if (progress is null)
            {
                progress = new AgendaAssignmentProgress
                {
                    AgendaAssignmentKey = assignment.AgendaAssignmentKey,
                    MemberKey = memberKey
                };
                _uow.AgendaItems.AddProgress(progress);
                // A tracked assignment picks the new row up by fix-up on Add; adding it again would count it twice.
                if (!assignment.Progress.Contains(progress))
                {
                    assignment.Progress.Add(progress);
                }
            }

            progress.Status = status;
            progress.ChangedByUserKey = actorUserKey;
            progress.ChangedAtUtc = nowUtc;
            assignment.Status = AgendaCompletionRules.TargetStatus(assignment, roster);
        }
        else
        {
            assignment.Status = status;
        }

        assignment.StatusChangedByUserKey = actorUserKey;
        assignment.StatusChangedAtUtc = nowUtc;
        AgendaCompletionRules.SetItemStatus(item, AgendaCompletionRules.ItemStatus(item, roster), nowUtc);
        item.UpdatedDate = nowUtc;
    }

    /// <summary>
    /// Records a move in the kurin's journal: <c>status</c> is what was moved — a part, a target, or
    /// the task when it has no targets — and <c>taskStatus</c> the task as a whole when it moved with
    /// it. <paramref name="movedFrom"/> is null when the task itself was moved. A move that left
    /// everything where it was is not recorded.
    /// </summary>
    public Task RecordAsync(
        AgendaItem item,
        string label,
        Guid? memberKey,
        AgendaItemStatus? movedFrom,
        AgendaItemStatus movedTo,
        AgendaItemStatus taskBefore,
        CancellationToken cancellationToken)
    {
        var changes = movedFrom is null
            ? JournalChangeRules.Of(("status", taskBefore, item.Status))
            : JournalChangeRules.Of(("status", movedFrom, movedTo), ("taskStatus", taskBefore, item.Status));
        if (changes.Count == 0)
        {
            return Task.CompletedTask;
        }

        return _audit.RecordAsync(
            new KurinJournalEntryModel(JournalArea.Agenda, JournalActionRules.Agenda.StatusChanged, item.AgendaItemKey, label, memberKey, changes, KurinKey: item.KurinKey),
            cancellationToken);
    }

    /// <summary>The author wants to know when the task they set moves as a whole — not when they moved it themselves.</summary>
    public async Task PublishAsync(AgendaItem item, Guid actorUserKey, CancellationToken cancellationToken)
    {
        if (item.CreatedByUserKey == Guid.Empty || item.CreatedByUserKey == actorUserKey)
        {
            return;
        }

        await _events.PublishAsync(
            new AgendaItemStatusChanged(
                item.AgendaItemKey,
                item.KurinKey,
                item.Kind,
                item.Title,
                item.Status,
                item.CreatedByUserKey,
                actorUserKey),
            cancellationToken);
    }
}

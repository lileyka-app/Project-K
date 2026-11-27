using ProjectK.Common.Contracts.AgendaModule;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.AgendaModule;
using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Models.AgendaModule;
using ProjectK.Common.Rules.AgendaModule;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Services;

/// <summary>
/// One answer per (event, occurrence, account): a fresh answer overwrites the old one for that
/// occurrence only. Shared by the calendar and the dashboard so both write the same row the same
/// way. Does not save.
/// <para>
/// A write contract on purpose: the answer from the dashboard is the caller's own action, saved in
/// the caller's transaction and shown in its reply at once. An event handled after the save could
/// not give that.
/// </para>
/// </summary>
internal interface IAgendaResponseService
{
    /// <summary>
    /// The person's answer to one occurrence of an event of any kurin they stand in. Checks what the
    /// calendar checks: that it is an event, that the person sees it from its kurin
    /// (<paramref name="viewers"/> holds how each of their kurins sees them) and that the series has an
    /// occurrence starting at <paramref name="occurrenceStartUtc"/> (null for a one-off).
    /// </summary>
    Task<AgendaResponseOutcome> AnswerAsync(
        IReadOnlyCollection<AgendaViewerContextModel> viewers,
        Guid agendaItemKey,
        DateTime? occurrenceStartUtc,
        AgendaResponseStatus status,
        DateTime nowUtc,
        CancellationToken cancellationToken);

    /// <summary>Stages the answer under an occurrence key already resolved (<c>AgendaOccurrenceRules</c>).</summary>
    Task UpsertAsync(
        Guid agendaItemKey,
        Guid userKey,
        DateTime? occurrenceKey,
        AgendaResponseStatus status,
        DateTime nowUtc,
        CancellationToken cancellationToken);
}

/// <inheritdoc />
internal sealed class AgendaResponseService : IAgendaResponseService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IKraiModule _profiles;

    public AgendaResponseService(IUnitOfWork unitOfWork, IKraiModule profiles)
    {
        _unitOfWork = unitOfWork;
        _profiles = profiles;
    }

    public async Task<AgendaResponseOutcome> AnswerAsync(
        IReadOnlyCollection<AgendaViewerContextModel> viewers,
        Guid agendaItemKey,
        DateTime? occurrenceStartUtc,
        AgendaResponseStatus status,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var item = await _unitOfWork.AgendaItems.GetByKeyWithAssignmentsAsync(agendaItemKey, cancellationToken);
        if (item is null || item.Kind != AgendaItemKind.Event)
        {
            return AgendaResponseOutcome.NoSuchEvent;
        }

        var viewer = viewers.FirstOrDefault(v => v.KurinKey == item.KurinKey);
        if (viewer?.ViewerUserKey is not { } userKey || !AgendaVisibilityRules.IsVisible(item, viewer.ToScope()))
        {
            return AgendaResponseOutcome.NotVisible;
        }

        var zone = await _profiles.ForKurinAsync(item.KurinKey, cancellationToken);
        if (!AgendaOccurrenceRules.TryResolveKey(item, occurrenceStartUtc, zone, out var occurrenceKey))
        {
            return AgendaResponseOutcome.NoSuchOccurrence;
        }

        await UpsertAsync(item.AgendaItemKey, userKey, occurrenceKey, status, nowUtc, cancellationToken);
        return AgendaResponseOutcome.Staged;
    }

    public async Task UpsertAsync(Guid agendaItemKey, Guid userKey, DateTime? occurrenceKey, AgendaResponseStatus status, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var existing = await _unitOfWork.AgendaResponses.GetForItemAndUserAsync(agendaItemKey, userKey, occurrenceKey, cancellationToken);
        if (existing is null)
        {
            _unitOfWork.AgendaResponses.Create(new AgendaResponse
            {
                AgendaItemKey = agendaItemKey,
                UserKey = userKey,
                OccurrenceStartUtc = occurrenceKey,
                Status = status,
                RespondedAtUtc = nowUtc
            }, cancellationToken);
        }
        else if (existing.Status != status)
        {
            // Re-time on change so switching to «Going» joins the back of the queue rather than keeping
            // an earlier «Maybe» slot.
            existing.Status = status;
            existing.RespondedAtUtc = nowUtc;
            existing.UpdatedDate = nowUtc;
            _unitOfWork.AgendaResponses.Update(existing, cancellationToken);
        }
    }
}

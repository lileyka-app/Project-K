using ProjectK.Common.Contracts.AgendaModule;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.AgendaModule;
using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Models.AgendaModule;
using ProjectK.Common.Rules.AgendaModule;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Services;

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

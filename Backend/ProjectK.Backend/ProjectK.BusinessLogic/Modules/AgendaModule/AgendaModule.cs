using ProjectK.BusinessLogic.Modules.AgendaModule.Services;
using ProjectK.Common.Contracts.AgendaModule;
using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Models.AgendaModule;

namespace ProjectK.BusinessLogic.Modules.AgendaModule;

/// <summary>The agenda's door: forwards to the module's read and viewer services.</summary>
internal sealed class AgendaModule : IAgendaModule
{
    private readonly AgendaReadService _reads;
    private readonly AgendaViewerService _viewers;

    public AgendaModule(AgendaReadService reads, AgendaViewerService viewers)
    {
        _reads = reads;
        _viewers = viewers;
    }

    public Task<IReadOnlyList<AgendaViewerItemModel>> GetTasksForViewerAsync(AgendaViewerContextModel viewer, CancellationToken cancellationToken = default) =>
        _reads.GetTasksForViewerAsync(viewer, cancellationToken);

    public Task<IReadOnlyList<AgendaViewerItemModel>> GetInWindowForViewerAsync(AgendaViewerContextModel viewer, AgendaWindowModel window, CancellationToken cancellationToken = default) =>
        _reads.GetInWindowForViewerAsync(viewer, window, cancellationToken);

    public Task<IReadOnlyList<AgendaCategorySummaryModel>> GetCategoriesAsync(Guid kurinKey, bool includeArchived, CancellationToken cancellationToken = default) =>
        _reads.GetCategoriesAsync(kurinKey, includeArchived, cancellationToken);

    public Task<AgendaCategorySummaryModel?> FindCategoryAsync(Guid agendaCategoryKey, CancellationToken cancellationToken = default) =>
        _reads.FindCategoryAsync(agendaCategoryKey, cancellationToken);

    public Task<AgendaEventSummaryModel?> FindEventAsync(Guid agendaItemKey, CancellationToken cancellationToken = default) =>
        _reads.FindEventAsync(agendaItemKey, cancellationToken);

    public Task<AgendaEventOccurrenceModel?> FindOccurrenceAsync(Guid kurinKey, Guid agendaItemKey, DateTime occurrenceStartUtc, TimeZoneInfo zone, CancellationToken cancellationToken = default) =>
        _reads.FindOccurrenceAsync(kurinKey, agendaItemKey, occurrenceStartUtc, zone, cancellationToken);

    public Task<IReadOnlyDictionary<Guid, AgendaResponseStatus>> GetAnswersAsync(Guid agendaItemKey, DateTime? occurrenceKey, CancellationToken cancellationToken = default) =>
        _reads.GetAnswersAsync(agendaItemKey, occurrenceKey, cancellationToken);

    public Task<IReadOnlyDictionary<Guid, Guid?>> GetCategoryKeysAsync(IReadOnlyCollection<Guid> agendaItemKeys, CancellationToken cancellationToken = default) =>
        _reads.GetCategoryKeysAsync(agendaItemKeys, cancellationToken);

    public Task<IReadOnlyList<AgendaKurinViewerModel>> GetForCurrentAccountAsync(CancellationToken cancellationToken = default) =>
        _viewers.GetForCurrentAccountAsync(cancellationToken);

    public Task<IReadOnlyList<AgendaKurinViewerModel>> GetForAccountAsync(Guid userKey, CancellationToken cancellationToken = default) =>
        _viewers.GetForAccountAsync(userKey, cancellationToken);
}

using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Models.AgendaModule;

namespace ProjectK.Common.Contracts.AgendaModule;

/// <summary>
/// The agenda's door: what it tells others about its tasks, events and groups of events, and how it
/// sees an account in each of its kurins. Every answer is a model: a task's state for one person is worked out against the people its targets stand for now,
/// and a series' days in the kurin's zone, and only the agenda knows how to do either.
/// </summary>
public interface IAgendaModule
{
    /// <summary>
    /// The live tasks the viewer sees in their kurin, dated or not, each with the viewer's state and
    /// whether they may move it.
    /// </summary>
    Task<IReadOnlyList<AgendaViewerItemModel>> GetTasksForViewerAsync(
        AgendaViewerContextModel viewer,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The dated items the viewer sees in their kurin within <paramref name="window"/>, events with their
    /// occurrences in it.
    /// </summary>
    Task<IReadOnlyList<AgendaViewerItemModel>> GetInWindowForViewerAsync(
        AgendaViewerContextModel viewer,
        AgendaWindowModel window,
        CancellationToken cancellationToken = default);

    /// <summary>The kurin's groups of events, by name, archived ones too when asked.</summary>
    Task<IReadOnlyList<AgendaCategorySummaryModel>> GetCategoriesAsync(
        Guid kurinKey,
        bool includeArchived,
        CancellationToken cancellationToken = default);

    /// <summary>One group of events, of any kurin; null when there is none.</summary>
    Task<AgendaCategorySummaryModel?> FindCategoryAsync(Guid agendaCategoryKey, CancellationToken cancellationToken = default);

    /// <summary>One event, of any kurin; null when there is none or it is a task.</summary>
    Task<AgendaEventSummaryModel?> FindEventAsync(Guid agendaItemKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// One occurrence of an event of the kurin. Null when there is no such event here, it has no date,
    /// or the series has no occurrence starting at <paramref name="occurrenceStartUtc"/> in
    /// <paramref name="zone"/>.
    /// </summary>
    Task<AgendaEventOccurrenceModel?> FindOccurrenceAsync(
        Guid kurinKey,
        Guid agendaItemKey,
        DateTime occurrenceStartUtc,
        TimeZoneInfo zone,
        CancellationToken cancellationToken = default);

    /// <summary>Everyone's answer to one occurrence of an event (null key for a one-off), by account.</summary>
    Task<IReadOnlyDictionary<Guid, AgendaResponseStatus>> GetAnswersAsync(
        Guid agendaItemKey,
        DateTime? occurrenceKey,
        CancellationToken cancellationToken = default);

    /// <summary>The group of events each of these items belongs to, in one read; an item in none maps to null.</summary>
    Task<IReadOnlyDictionary<Guid, Guid?>> GetCategoryKeysAsync(
        IReadOnlyCollection<Guid> agendaItemKeys,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// How the account behind the request's token is seen by the agenda of every kurin it stands in now:
    /// the membership, the agenda's view of the person there, the roles their offices there amount to and
    /// the гуртки they lead, in the order of the kurins' numbers. Empty when nobody is signed in or no
    /// person stands behind it.
    /// </summary>
    Task<IReadOnlyList<AgendaKurinViewerModel>> GetForCurrentAccountAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// The same for an account named by key rather than by the token — the calendar link, fetched by a
    /// calendar app that signs nobody in. Empty when no person stands behind it.
    /// </summary>
    Task<IReadOnlyList<AgendaKurinViewerModel>> GetForAccountAsync(Guid userKey, CancellationToken cancellationToken = default);
}

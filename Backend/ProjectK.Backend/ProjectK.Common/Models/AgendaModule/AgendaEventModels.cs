using ProjectK.Common.Enums.AgendaModule;

namespace ProjectK.Common.Models.AgendaModule;

/// <summary>One occurrence of an event, checked to be a day the series really falls on.</summary>
/// <param name="StartUtc">The occurrence's start, marked UTC.</param>
/// <param name="OccurrenceKey">What answers to this occurrence are kept under: its start for a series, null for a one-off.</param>
public sealed record AgendaEventOccurrenceModel(AgendaEventSummaryModel Event, DateTime StartUtc, DateTime? EndUtc, DateTime? OccurrenceKey);

/// <summary>An event of a kurin, as another module reads it: what it is called and whom it is aimed at.</summary>
/// <param name="IsAimedAtKurin">Aimed at the whole kurin.</param>
/// <param name="GroupKeys">The гуртки it is aimed at.</param>
/// <param name="MemberKeys">The people it is aimed at by name.</param>
/// <param name="TagKeys">The tags it is aimed at.</param>
public sealed record AgendaEventSummaryModel(
    Guid AgendaItemKey,
    Guid KurinKey,
    string Title,
    Guid? AgendaCategoryKey,
    bool IsAllDay,
    bool IsRecurring,
    bool IsAimedAtKurin,
    IReadOnlyCollection<Guid> GroupKeys,
    IReadOnlyCollection<Guid> MemberKeys,
    IReadOnlyCollection<Guid> TagKeys);

/// <summary>One materialised occurrence of a (possibly recurring) item.</summary>
public readonly record struct AgendaOccurrenceModel(DateTime StartUtc, DateTime? EndUtc);

/// <summary>One occurrence of an event, with the person's answer to it when that was asked for.</summary>
/// <param name="OccurrenceKey">What answers to this occurrence are kept under: its start for a series, null for a one-off.</param>
public sealed record AgendaViewerOccurrenceModel(DateTime StartUtc, DateTime? EndUtc, DateTime? OccurrenceKey, AgendaResponseStatus? Answer);

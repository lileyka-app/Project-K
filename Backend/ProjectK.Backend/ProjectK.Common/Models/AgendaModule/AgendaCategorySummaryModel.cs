namespace ProjectK.Common.Models.AgendaModule;

/// <summary>A group of events of the kurin, as other modules name and colour it.</summary>
public sealed record AgendaCategorySummaryModel(
    Guid AgendaCategoryKey,
    Guid KurinKey,
    string Name,
    string ColorHex,
    string? Icon,
    bool RsvpRequired,
    bool IsKurinSchedule,
    int? DefaultDurationMinutes);

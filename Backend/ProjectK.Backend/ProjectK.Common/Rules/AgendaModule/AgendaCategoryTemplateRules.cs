using ProjectK.Common.Entities.AgendaModule;

namespace ProjectK.Common.Rules.AgendaModule;

/// <summary>
/// The event groups a kurin starts with, so its calendar is not empty and grey on the first day:
/// сходини, заходи, табори. Only a kurin with no groups at all gets them, and from then on they are the
/// kurin's own to rename, recolour or archive. The same three are written into kurins that existed before
/// this by migration <c>AddAgendaCategoryTemplates</c>; change one, and the other stays as it was.
/// </summary>
public static class AgendaCategoryTemplateRules
{
    /// <summary>Fresh template groups for this kurin, in the order the manager lists them.</summary>
    public static IReadOnlyList<AgendaCategory> For(Guid kurinKey) =>
    [
        new()
        {
            KurinKey = kurinKey,
            Name = "Сходини",
            ColorHex = "#2F855A",
            Icon = "pi pi-users",
            RsvpRequired = false,
            DefaultDurationMinutes = 120,
            ReminderLeadMinutes = 60,
            // Every гурток's сходини are one schedule the whole kurin sees.
            IsKurinSchedule = true
        },
        new()
        {
            KurinKey = kurinKey,
            Name = "Заходи",
            ColorHex = "#2B6CB0",
            Icon = "pi pi-flag",
            RsvpRequired = true,
            DefaultDurationMinutes = 180,
            ReminderLeadMinutes = 120
        },
        new()
        {
            KurinKey = kurinKey,
            Name = "Табори",
            ColorHex = "#B7791F",
            Icon = "pi pi-sun",
            RsvpRequired = true,
            ReminderLeadMinutes = 24 * 60,
            Capacity = 30,
            WaitlistEnabled = true,
            DefaultDescription = "Що взяти: спальник, каремат, посуд, документи, гроші на дорогу."
        },
    ];
}

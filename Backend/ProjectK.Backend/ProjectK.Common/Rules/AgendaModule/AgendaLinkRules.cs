using ProjectK.Common.Enums.AgendaModule;

namespace ProjectK.Common.Rules.AgendaModule;

/// <summary>
/// Where a task or an event opens on the client, for notifications and calendar files alike.
/// <para>
/// Fixed strings of the calendar link that more than one module writes.
/// </para>
/// </summary>
public static class AgendaLinkRules
{
    public static string For(AgendaItemKind kind, Guid kurinKey) =>
        kind == AgendaItemKind.Task ? $"/tasks/{kurinKey}" : $"/calendar/{kurinKey}";

    /// <summary>Where the person replaces a calendar link that was switched off.</summary>
    public const string SettingsRoute = "/settings/account#calendar";
}

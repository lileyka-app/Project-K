using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Rules.AgendaModule;

namespace ProjectK.BusinessLogic.Modules.NotificationsModule.Rules;

/// <summary>
/// Where an agenda change turns into an inbox entry. The route and the wording are worked out here
/// from what the event says — a task belongs to the board, an event to the calendar — so the agenda
/// itself no longer holds a screen path.
/// <para>
/// Where a notice about a request between kurins opens on the client.
/// </para>
/// </summary>
internal static class NotificationRules
{
    public static string RouteFor(AgendaItemKind kind, Guid kurinKey) =>
        AgendaLinkRules.For(kind, kurinKey);

    public static string KindWord(AgendaItemKind kind) =>
        kind == AgendaItemKind.Task ? "Задачу" : "Подію";

    public const string Route = "/kurin/registry/transfers";

    /// <summary>Where a person answers a kurin's invitation themself.</summary>
    public const string PersonRoute = "/invitations";
}

namespace ProjectK.Common.Enums.AgendaModule;

/// <summary>A member's answer to an event invitation (only meaningful for <c>AgendaItemKind.Event</c>).</summary>
public enum AgendaResponseStatus
{
    Going = 0,
    NotGoing = 1,
    Maybe = 2
}

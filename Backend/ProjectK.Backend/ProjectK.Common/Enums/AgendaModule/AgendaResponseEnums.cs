namespace ProjectK.Common.Enums.AgendaModule;

/// <summary>How an answer to an event came out. Not stored.</summary>
public enum AgendaResponseOutcome
{
    /// <summary>The answer is staged; the caller saves it.</summary>
    Staged,

    /// <summary>There is no such event.</summary>
    NoSuchEvent,

    /// <summary>The person could not see the event from its kurin's calendar.</summary>
    NotVisible,

    /// <summary>The event has no occurrence starting at the time given.</summary>
    NoSuchOccurrence
}

/// <summary>A member's answer to an event invitation (only meaningful for <c>AgendaItemKind.Event</c>).</summary>
public enum AgendaResponseStatus
{
    Going = 0,
    NotGoing = 1,
    Maybe = 2
}

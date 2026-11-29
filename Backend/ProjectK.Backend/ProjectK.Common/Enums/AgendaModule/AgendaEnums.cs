namespace ProjectK.Common.Enums.AgendaModule;

/// <summary>Why an event is on the viewer's calendar.</summary>
public enum AgendaAudience
{
    /// <summary>It is aimed at them, or they raised it: theirs to answer, follow or edit.</summary>
    Assigned = 0,

    /// <summary>Only because its group is «графік куреня»: there to see, not to answer.</summary>
    Schedule = 1
}

/// <summary>
/// How a task aimed at a group of people — a гурток, the kurin, a провід — is done. Chosen per target
/// by the author; a <see cref="AgendaTargetType.Member"/> target is always <see cref="Shared"/>.
/// </summary>
public enum AgendaCompletionMode
{
    /// <summary>One result for the whole target, moved by those who run it (its провід, the author, the whole kurin).</summary>
    Shared = 0,

    /// <summary>One result for the whole target, which anyone in it may move.</summary>
    SharedByAnyone = 1,

    /// <summary>Everyone in the target does their own; the target is done once all of them are.</summary>
    PerMember = 2
}

/// <summary>
/// Distinguishes a plain calendar event from a trackable board task. Both kinds live in one
/// <see cref="ProjectK.Common.Entities.AgendaModule.AgendaItem"/> so the calendar can render
/// either, while only tasks flow through the Todo/InProgress/Done board.
/// </summary>
public enum AgendaItemKind
{
    Event = 0,
    Task = 1
}

/// <summary>
/// Board column of a task. Adding a status is a single enum entry here plus a matching label/colour
/// map on the frontend (agenda-status.config.ts); the value is persisted as int so order is stable.
/// Events keep <see cref="Todo"/> and ignore this on the UI.
/// </summary>
public enum AgendaItemStatus
{
    Todo = 0,
    InProgress = 1,
    Done = 2
}

/// <summary>How the board orders a column.</summary>
public enum AgendaBoardSort
{
    /// <summary>Nearest deadline first; tasks without one last.</summary>
    Due = 0,
    /// <summary>Last touched first.</summary>
    Recent = 1,
    /// <summary>Newest first.</summary>
    Created = 2,
    Title = 3
}

/// <summary>
/// What an <see cref="ProjectK.Common.Entities.AgendaModule.AgendaAssignment"/> points at.
/// The assignment's TargetKey is a KurinKey, GroupKey or MemberKey depending on this value, which is
/// how one item can be aimed at the whole kurin, specific groups and individual members at once.
/// </summary>
public enum AgendaTargetType
{
    Kurin = 0,
    Group = 1,
    Member = 2,

    /// <summary>A провід/КВ — <c>TargetKey</c> is a <c>LeadershipKey</c> (Type KV/Kurin/Group).</summary>
    Leadership = 3,

    /// <summary>
    /// Everyone carrying a kurin tag — <c>TargetKey</c> is a <c>KurinTagKey</c>. Read at the time it is
    /// asked, like a гурток: whoever gets the tag later gets what was assigned to it.
    /// </summary>
    Tag = 4
}

/// <summary>How an agenda item repeats. <c>None</c> is a one-off; the rest step by a whole interval.</summary>
public enum RecurrenceFrequency
{
    None = 0,
    Weekly = 1,
    Monthly = 2,
    Yearly = 3
}

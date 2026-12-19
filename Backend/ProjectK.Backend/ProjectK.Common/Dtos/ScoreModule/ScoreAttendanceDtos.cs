using ProjectK.Common.Enums.AgendaModule;

namespace ProjectK.Common.Dtos.ScoreModule;

public sealed record AttendanceMarkDto
{
    public required string? MarkedByName { get; init; }
    public required DateTime MarkedAtUtc { get; init; }
}

/// <summary>Who was at one occurrence of an event, and what was given there.</summary>
public sealed record AttendanceSheetDto
{
    public required Guid KurinKey { get; init; }
    public required Guid AgendaItemKey { get; init; }
    public required DateTime OccurrenceStartUtc { get; init; }
    public required DateTime? OccurrenceEndUtc { get; init; }
    public required bool IsAllDay { get; init; }
    public required bool IsRecurring { get; init; }
    public required string Title { get; init; }
    public required Guid? CategoryKey { get; init; }
    public required string? CategoryName { get; init; }
    public required string? CategoryColorHex { get; init; }
    public required string? CategoryIcon { get; init; }
    /// <summary>What a mark here is worth now.</summary>
    public required int AttendancePoints { get; init; }
    /// <summary>Whether the event has a rate of its own, over its group's.</summary>
    public required bool HasOwnRate { get; init; }
    public required IReadOnlyList<SheetMemberDto> People { get; init; }
    public required IReadOnlyList<SheetGroupDto> Groups { get; init; }
    public required IReadOnlyList<ScoreItemDto> Items { get; init; }
    public required bool CanManage { get; init; }
    /// <summary>Whether the caller marks everyone the event was for, and so may say it did not take place.</summary>
    public required bool CanSayNotHeld { get; init; }
    /// <summary>Set when someone said the occurrence did not take place; nobody is marked then.</summary>
    public required OccurrenceNotHeldDto? NotHeld { get; init; }
}

/// <summary>What became of each person a mark was asked for.</summary>
public sealed record MarkAttendanceResultDto
{
    public required Guid MembershipKey { get; init; }
    /// <summary><c>Marked</c> now, or <c>AlreadyMarked</c> by someone before.</summary>
    public required string Outcome { get; init; }
    public required string? MarkedByName { get; init; }
}

/// <summary>Who said an occurrence did not take place, and when.</summary>
public sealed record OccurrenceNotHeldDto
{
    public required string? MarkedByName { get; init; }
    public required DateTime MarkedAtUtc { get; init; }
}

public sealed record ScoreAttendanceRateDto
{
    public required Guid? AgendaCategoryKey { get; init; }
    public required string? CategoryName { get; init; }
    public required string? CategoryColorHex { get; init; }
    public required string? CategoryIcon { get; init; }
    public required int Points { get; init; }
}

public sealed record SheetGroupDto
{
    public required Guid GroupKey { get; init; }
    public required string GroupName { get; init; }
    public required bool CanScore { get; init; }
    public required IReadOnlyList<ScoreEntryDto> Entries { get; init; }
}

public sealed record SheetMemberDto
{
    public required Guid MembershipKey { get; init; }
    public required Guid MemberKey { get; init; }
    public required string FullName { get; init; }
    public required Guid? GroupKey { get; init; }
    public required string GroupName { get; init; }
    /// <summary>The person's answer to the invitation, if they gave one.</summary>
    public required AgendaResponseStatus? Rsvp { get; init; }
    /// <summary>Whether the event was aimed at them — at the kurin, their гурток or them by name.</summary>
    public required bool IsAssigned { get; init; }
    public required AttendanceMarkDto? Attendance { get; init; }
    /// <summary>Whether the caller may mark or score this person.</summary>
    public required bool CanScore { get; init; }
    public required IReadOnlyList<ScoreEntryDto> Entries { get; init; }
}

/// <summary>Marks these people present at one occurrence; those already marked are left as they are.</summary>
public sealed class MarkAttendanceRequest
{
    public IReadOnlyList<Guid> MembershipKeys { get; set; } = [];
}

/// <summary>
/// What being at an event is worth, for a group of events or for one event; exactly one key is set.
/// Null points take an event's own rate off, so it is worth its group's again.
/// </summary>
public sealed class SetScoreAttendanceRateRequest
{
    public Guid? AgendaCategoryKey { get; set; }
    public Guid? AgendaItemKey { get; set; }
    public int? Points { get; set; }
}

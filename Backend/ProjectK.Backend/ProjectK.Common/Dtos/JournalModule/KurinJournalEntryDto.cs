using ProjectK.Common.Enums.JournalModule;

namespace ProjectK.Common.Dtos.JournalModule;

/// <summary>
/// One journal entry, complete: who did it and in which role, what it was about and to whom, and
/// what changed. Everything is a snapshot from the time, so the page needs no second lookup.
/// </summary>
public sealed record KurinJournalEntryDto(
    Guid Key,
    DateTime OccurredAtUtc,
    JournalArea Area,
    string Action,
    Guid? ActorUserKey,
    string? ActorName,
    string ActorRole,
    Guid? SubjectMemberKey,
    string? SubjectMemberName,
    Guid SubjectKey,
    string SubjectLabel,
    IReadOnlyList<JournalChangeDto> Changes,
    string? Note);

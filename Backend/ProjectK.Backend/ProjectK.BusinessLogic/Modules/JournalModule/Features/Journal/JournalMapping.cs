using ProjectK.Common.Dtos.JournalModule;
using ProjectK.Common.Entities.JournalModule;

namespace ProjectK.BusinessLogic.Modules.JournalModule.Features.Journal;

internal static class JournalMapping
{
    /// <summary>The entry as the journal page shows it, under the subject label the caller worked out.</summary>
    public static KurinJournalEntryDto ToDto(this KurinJournalEntry entry, string subjectLabel) => new(
        Key: entry.KurinJournalEntryKey,
        OccurredAtUtc: entry.OccurredAtUtc,
        Area: entry.Area,
        Action: entry.Action,
        ActorUserKey: entry.ActorUserKey,
        ActorName: entry.ActorName,
        ActorRole: entry.ActorRole,
        SubjectMemberKey: entry.SubjectMemberKey,
        SubjectMemberName: entry.SubjectMemberName,
        SubjectKey: entry.SubjectKey,
        SubjectLabel: subjectLabel,
        Changes: entry.Changes,
        Note: entry.Note);
}

using System.Text.Json.Serialization;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Rules.JournalModule;

namespace ProjectK.Common.Dtos.JournalModule;

/// <summary>
/// One field of a journal entry: what it was and what it became. A field of a person's private
/// data carries neither value, only <see cref="Redacted"/> — the journal says it changed, never to what.
/// </summary>
/// <param name="Field">The field, by its JSON name.</param>
/// <param name="From">The value before; null when there was none.</param>
/// <param name="To">The value after; null when there is none.</param>
/// <param name="Redacted">True when the values are private data and were left out.</param>
public sealed record JournalChangeDto(
    [property: JsonPropertyName("field")] string Field,
    [property: JsonPropertyName("from"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? From,
    [property: JsonPropertyName("to"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? To,
    [property: JsonPropertyName("redacted"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool Redacted = false)
{
    /// <summary>The same change without its values when the field is private data; unchanged otherwise.</summary>
    public JournalChangeDto Sanitized() =>
        JournalChangeRules.IsPrivate(Field) ? new JournalChangeDto(Field, null, null, Redacted: true) : this;
}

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

/// <summary>One page of the kurin's journal, newest first.</summary>
/// <param name="Items">The entries.</param>
/// <param name="HasMore">Whether an older page follows.</param>
public sealed record KurinJournalPageDto(IReadOnlyList<KurinJournalEntryDto> Items, bool HasMore);

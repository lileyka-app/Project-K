using ProjectK.Common.Enums.JournalModule;

namespace ProjectK.Common.Models.JournalModule;

/// <summary>
/// Which of a kurin's journal entries to read. Every filter that is set narrows the result; the
/// period runs from <see cref="FromUtc"/> inclusive to <see cref="ToUtc"/> exclusive.
/// </summary>
/// <param name="KurinKey">The kurin.</param>
/// <param name="Area">Only this part of the kurin.</param>
/// <param name="MemberKey">Only entries about this person.</param>
/// <param name="ActorUserKey">Only what this account did.</param>
/// <param name="FromUtc">Not before.</param>
/// <param name="ToUtc">Before.</param>
/// <param name="Visibility">How far the reader sees; null for the whole kurin.</param>
public sealed record KurinJournalFilterModel(
    Guid KurinKey,
    JournalArea? Area = null,
    Guid? MemberKey = null,
    Guid? ActorUserKey = null,
    DateTime? FromUtc = null,
    DateTime? ToUtc = null,
    JournalVisibilityModel? Visibility = null);

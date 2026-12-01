using ProjectK.Common.Dtos.JournalModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Rules.JournalModule;

namespace ProjectK.Common.Models.JournalModule;

/// <summary>Who did it, as a trail or the kurin's journal will remember them.</summary>
/// <param name="UserKey">The account; null when nobody is signed in.</param>
/// <param name="Name">The name a person will read.</param>
/// <param name="Role">The office that authorised the action.</param>
public sealed record JournalAuthorModel(Guid? UserKey, string? Name, string Role);

/// <summary>
/// An own-group reader's part of the journal: entries about people in <see cref="GroupKeys"/> at the
/// time, and entries about the reader. Entries about the kurin as a whole are not in it.
/// </summary>
/// <param name="GroupKeys">The гуртки the reader leads.</param>
/// <param name="OwnMemberKey">The reader's own person, when the account has one.</param>
public sealed record JournalVisibilityModel(IReadOnlyCollection<Guid> GroupKeys, Guid? OwnMemberKey);

/// <summary>
/// What a handler tells the kurin's journal. The kurin, the actor, the time and the subject's name
/// and гурток are filled in by the journal itself, so every entry is stamped the same way.
/// </summary>
/// <param name="Area">The part of the kurin it is about.</param>
/// <param name="Action">One of <see cref="JournalActionRules"/>.</param>
/// <param name="SubjectKey">The record acted on.</param>
/// <param name="SubjectLabel">What that record is called now.</param>
/// <param name="SubjectMemberKey">The person it is about, when it is about a person.</param>
/// <param name="Changes">What changed; see <see cref="JournalChangeRules"/>.</param>
/// <param name="Note">A note the actor left with it.</param>
/// <param name="KurinKey">
/// The kurin it belongs to, when the handler knows it from the record acted on — its settings, a
/// membership in it. Without it the entry goes to the kurin the request acts in, and an unscoped
/// admin's change to a kurin's settings would have nowhere to go.
/// </param>
public sealed record KurinJournalEntryModel(
    JournalArea Area,
    string Action,
    Guid SubjectKey,
    string SubjectLabel,
    Guid? SubjectMemberKey = null,
    IReadOnlyList<JournalChangeDto>? Changes = null,
    string? Note = null,
    Guid? KurinKey = null);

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

using ProjectK.Common.Dtos.JournalModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Rules.JournalModule;

namespace ProjectK.Common.Models.JournalModule;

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

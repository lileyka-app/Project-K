using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Rules.KurinModule;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.Common.Dtos.KurinModule;

/// <summary>
/// One youth of the гурток and what decides their edition. With nothing started they simply follow
/// the гурток.
/// </summary>
/// <param name="MemberKey">The youth.</param>
/// <param name="FullName">Their name as the settings list shows it.</param>
/// <param name="HasStarted">Whether they have any probe under way or closed.</param>
/// <param name="Edition">The edition of <paramref name="ProbeTitle"/>; meaningful only when <paramref name="HasStarted"/>.</param>
/// <param name="ProbeTitle">The probe that decides their edition.</param>
/// <param name="IsHeld">They closed <paramref name="ProbeTitle"/>, past the first place: they finish its
/// edition whatever the гурток chooses. Otherwise the probe is only under way and they move with the гурток.</param>
public sealed record GroupMemberStandingDto(
    Guid MemberKey,
    string FullName,
    bool HasStarted,
    string? Edition,
    string? ProbeTitle,
    bool IsHeld);

/// <summary>
/// The card, whether this kurin already has them, and the kurins they stand in now. Those kurins are
/// named only by number: the person handed over their code so this kurin could ask for them, and
/// asking means asking a particular kurin — «перевести» from it, or «прийняти ще й до нас» alongside it.
/// No contact details, and nothing about kurins they once left.
/// </summary>
public sealed record MembershipCandidateDto(
    MembershipCandidateMemberDto Member,
    bool AlreadyInThisKurin,
    IReadOnlyList<MembershipTransferKurinDto> CurrentKurins,
    MembershipTransferOptionsDto Offer);

/// <summary>
/// The person a public code names, as a провід confirms them before asking for them: enough to be
/// sure it is the right person, and how many kurins they stand in now — never which. Which ones this
/// kurin may know is <see cref="MembershipCandidateDto.CurrentKurins"/>'s to say.
/// </summary>
public sealed record MembershipCandidateMemberDto(
    Guid MemberKey,
    string PublicId,
    string FirstName,
    string LastName,
    string? ProfilePhotoBlobName,
    int CurrentMembershipCount,
    string FullName,
    bool IsPlastunka = false);

/// <summary>
/// One stretch of belonging, as the kurin module reports it. Carries the kurin's own details so the
/// reader does not have to go and look them up — this crosses a module boundary, and one day a
/// network with it.
/// </summary>
public sealed record MembershipDto(
    Guid MembershipKey,
    Guid KurinKey,
    int? KurinNumber,
    Ulad Branch,
    string? KurinNamedAfter,
    Guid? GroupKey,
    string? GroupName,
    MembershipKind Kind,
    DateTime JoinedAtUtc,
    DateTime? LeftAtUtc,
    IReadOnlyList<KurinNumberingDto>? KurinBranches = null)
{
    public bool IsCurrent => LeftAtUtc is null;

    /// <summary>Every гілка of the kurin with its number there; the main one alone when only that was read.</summary>
    public IReadOnlyList<KurinNumberingDto> Numbering => KurinBranches ?? [new KurinNumberingDto(Branch, KurinNumber)];

    /// <summary>
    /// The same stretch in the person's own line. A kurin in both senior гілки holds a сеніор in its
    /// УПС and a старший пластун in its УСП, whichever гілка is the kurin's main one; the ступінь
    /// decides, not the kurin. Unchanged when the kurin has no гілка of that line.
    /// </summary>
    public MembershipDto InLineOf(IEnumerable<PlastLevel> levels)
    {
        var line = PlastLevelRules.Highest(levels) is { } top ? PlastLevelRules.BranchOf(top) : Ulad.UPYu;
        if (line == Branch || !KurinUladRules.IsSenior(line) || !KurinUladRules.IsSenior(Branch))
        {
            return this;
        }

        return Numbering.FirstOrDefault(n => n.Branch == line) is { } numbering
            ? this with { Branch = numbering.Branch, KurinNumber = numbering.Number }
            : this;
    }
}

/// <summary>
/// One request between kurins as either side reads it. <see cref="Status"/> is <c>Expired</c> for a
/// request still pending past its date. <see cref="OwedToLeave"/> is filled for the answering kurin
/// on a pending «перевести»: while it is above zero the request cannot be approved.
/// </summary>
public sealed record MembershipTransferDto(
    Guid MembershipRequestKey,
    MembershipTransferKind Kind,
    string Status,
    Guid MemberKey,
    string MemberName,
    MembershipTransferKurinDto? FromKurin,
    MembershipTransferKurinDto ToKurin,
    MembershipKind MembershipKind,
    DateTime CreatedAtUtc,
    DateTime ExpiresAtUtc,
    DateTime? DecidedAtUtc,
    decimal OwedToLeave);

/// <summary>
/// A kurin as a request names it: enough to say «к. ч. 15 · ім. …», or «5-й курінь УСП» for a senior
/// one, and no more. A kurin nobody can find any more is a key and no name.
/// </summary>
public sealed record MembershipTransferKurinDto(Guid KurinKey, int? Number, string? NamedAfter, IReadOnlyList<KurinNumberingDto> Branches);

/// <summary>
/// What the asking kurin may offer a person and who will answer: the kurins to choose from, or the
/// person themself, or nobody when they are taken in at once. <paramref name="StillYouth"/>: a senior kurin
/// may not ask at all, the person is still in УПЮ. <paramref name="AlongsideAllowed"/>: «прийняти ще й до нас»
/// is offered; someone who already stands in a senior kurin moves to another one only by «перевести».
/// </summary>
public sealed record MembershipTransferOptionsDto(
    bool SeniorKurin,
    bool JoinsAtOnce,
    bool PersonAnswers,
    bool TransferAllowed,
    IReadOnlyList<MembershipTransferKurinDto> AskKurins,
    bool StillYouth = false,
    bool AlongsideAllowed = true);

/// <summary>A kurin's requests: those it has to answer and those it sent.</summary>
public sealed record MembershipTransfersDto(
    IReadOnlyList<MembershipTransferDto> Incoming,
    IReadOnlyList<MembershipTransferDto> Outgoing);

/// <summary>
/// What sending a request did. A person who stands in no kurin has nobody to ask: they are taken in
/// at once and <see cref="Joined"/> is true.
/// </summary>
public sealed record MembershipTransferSentDto(Guid? MembershipRequestKey, bool Joined, bool PersonAnswers = false);

/// <summary>One invitation as the person reads it: who asks, and how they would stand there.</summary>
public sealed record MyMembershipTransferDto(
    Guid MembershipRequestKey,
    MembershipTransferKurinDto Kurin,
    MembershipKind MembershipKind,
    DateTime CreatedAtUtc,
    DateTime ExpiresAtUtc);

/// <summary>Body of <c>POST api/me/invitations/{membershipRequestKey}/answer</c>.</summary>
public sealed class AnswerMembershipTransferRequest
{
    public bool Accept { get; set; }
}

/// <summary>Body of <c>POST api/kurin/{kurinKey}/membership-requests</c>.</summary>
public sealed class CreateMembershipTransferRequest
{
    /// <summary>The code the person handed over.</summary>
    public string? PublicId { get; set; }

    /// <summary>Instead of a code: someone who once stood in this kurin.</summary>
    public Guid? MemberKey { get; set; }

    public MembershipTransferKind Kind { get; set; } = MembershipTransferKind.Move;
    public MembershipKind MembershipKind { get; set; } = MembershipKind.Youth;

    /// <summary>The kurin to ask, when the person stands in several.</summary>
    public Guid? FromKurinKey { get; set; }
}

/// <summary>
/// Body of <c>POST api/kurin/{kurinKey}/memberships</c>. Name the person by key when they are already
/// on a screen in this kurin, or by their public code when they are not.
/// </summary>
public sealed class JoinKurinRequest
{
    public Guid MemberKey { get; set; }
    public string? PublicId { get; set; }
    public Guid? GroupKey { get; set; }
    public MembershipKind Kind { get; set; } = MembershipKind.Youth;
}

/// <summary>Body of <c>PUT api/kurin/{kurinKey}/memberships/{memberKey}/group</c>; a null гурток takes the person out of theirs.</summary>
public sealed class MoveToGroupRequest
{
    public Guid? GroupKey { get; set; }
}

using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.MemberModule;

namespace ProjectK.Common.Models.KurinModule;

/// <summary>A гурток by name, with the kurin it is in.</summary>
public sealed record GroupSummaryModel(Guid GroupKey, Guid KurinKey, string Name);

/// <summary>
/// An office a person on a roster holds in the roster's kurin, as stored: the seat, its провід, and
/// both ends — the person's own term and the провід's. Which of these make someone кадра, and which
/// one names them, is decided by whoever reads the row.
/// </summary>
public sealed record MemberListOfficeModel(
    Guid LeadershipHistoryKey,
    Guid MemberKey,
    Guid LeadershipKey,
    OfficeRole Role,
    LeadershipType Type,
    Guid? OfficeKurinKey,
    string? GroupName,
    DateOnly StartDate,
    DateOnly? EndDate,
    DateOnly? OfficeEndDate);

/// <summary>
/// An open membership of a person, with one гілка of the kurin it is in: a kurin that holds УСП and
/// УПС gives two rows. Read as stored; whether this makes the person a senior is
/// <c>SeniorStandingRules</c>' to say.
/// </summary>
public sealed record MembershipUladRowModel(MembershipKind Kind, Ulad Branch);

/// <summary>What a kurin lets its people under 18 do with their card: share it, which parts, and whether by a permanent link.</summary>
public sealed record MinorCardSharingModel(Guid KurinKey, bool MayShare, CardField Fields, bool MayLink);

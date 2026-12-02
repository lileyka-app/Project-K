using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.MemberModule;

namespace ProjectK.Common.Models.KurinModule;

/// <summary>
/// A person as a kurin holds them: who they are, and where in that kurin they stand now. The
/// placement is one open membership, so the same person read from another kurin answers differently.
/// </summary>
public sealed record KurinMemberModel(MemberSummaryModel Person, Guid KurinKey, Guid? GroupKey)
{
    public Guid MemberKey => Person.MemberKey;

    public Guid? UserKey => Person.UserKey;
}

/// <summary>
/// One membership of a kurin as another module needs to see it: whose it is, which гурток, what kind,
/// and for how long. Answered for the whole kurin, past memberships included.
/// </summary>
public sealed record KurinMembershipModel(
    Guid MembershipKey,
    Guid MemberKey,
    Guid? GroupKey,
    MembershipKind Kind,
    DateTime JoinedAtUtc,
    DateTime? LeftAtUtc);

/// <summary>
/// A закріплення за гуртком of a person on a roster, in the roster's kurin, revoked ones included:
/// whether it still counts is the reader's question, not the read's.
/// </summary>
public sealed record MemberListAssignmentModel(string GroupName, Guid GroupKurinKey, DateTime? RevokedAtUtc);

/// <summary>A ступінь a person on a roster reached, with the date, as stored.</summary>
public sealed record MemberListLevelModel(
    Guid PlastLevelHistoryKey,
    Guid MemberKey,
    PlastLevel PlastLevel,
    DateOnly DateAchieved,
    bool IsPlastunka);

/// <summary>
/// One person on a roster as the list read finds them, placed by one membership: who they are, the
/// ступені they reached, their open перестороги, and what they hold in that membership's kurin.
/// Projected in one query for a whole kurin, without the card's include graph.
/// <para>
/// Facts only, read as stored. Who counts as кадра, which office names the person, and which
/// ступінь is their latest are decided by the kurin module from these, so the roster and the
/// звіт куреня answer by the same rules (<c>KurinRosterRules</c>). What the viewer may see is
/// masked afterwards.
/// </para>
/// </summary>
public sealed record MemberListRowModel
{
    public required Guid MemberKey { get; init; }
    public required Guid? GroupKey { get; init; }

    /// <summary>The гурток's name; the registry prints it for a whole kurin at once.</summary>
    public required string? GroupName { get; init; }
    public required Guid KurinKey { get; init; }
    public required Guid? UserKey { get; init; }
    public required string FirstName { get; init; }
    public required string? MiddleName { get; init; }
    public required string LastName { get; init; }
    public required string Email { get; init; }
    public required string PhoneNumber { get; init; }
    public required DateOnly? DateOfBirth { get; init; }
    public required string? Address { get; init; }
    public required string? School { get; init; }

    /// <summary>The level stored on the record itself, for people whose history is older than it.</summary>
    public required PlastLevel? StoredPlastLevel { get; init; }
    public required string? ProfilePhotoBlobName { get; init; }
    public required MemberProfileVerificationStatus ProfileVerificationStatus { get; init; }
    public required DateTime? ProfileVerifiedAtUtc { get; init; }
    public required Guid? ProfileVerifiedByUserKey { get; init; }
    public required string? ProfileVerificationNote { get; init; }

    /// <summary>A пластунка rather than a пластун: her ступінь and roles are named by it.</summary>
    public bool IsPlastunka { get; init; }

    /// <summary>
    /// Every ступінь this person has reached, with the date. Read here and not only on the card
    /// because the registry is a column per ступінь across the whole kurin.
    /// </summary>
    public required List<MemberListLevelModel> PlastLevels { get; init; }

    /// <summary>The offices held now in this kurin — its own and its гуртки's. One held elsewhere is not this kurin's to show.</summary>
    public required List<MemberListOfficeModel> Offices { get; init; }

    /// <summary>
    /// The person's закріплення за гуртками of this kurin, by гурток name. Kept on the account, so a
    /// person without one has none.
    /// </summary>
    public required List<MemberListAssignmentModel> Assignments { get; init; }

    /// <summary>The перестороги not revoked.</summary>
    public required List<MemberListWarningModel> Warnings { get; init; }
}

/// <summary>A пересторога of a person on a roster, as stored; the roster reads only those not revoked.</summary>
public sealed record MemberListWarningModel(
    Guid MemberWarningKey,
    Guid MemberKey,
    MemberWarningLevel Level,
    DateTime IssuedAtUtc,
    DateTime ExpiresAtUtc,
    Guid IssuedByUserKey,
    Guid? RevokedByUserKey,
    DateTime? RevokedAtUtc);

/// <summary>
/// A person as a picker shows them, with the office that names them in the kurin asked about, or
/// none. The office is read as stored: a виховник closed over a гурток but never seated comes back
/// without one, and counting the assignment as an office is <c>MentorOfficeRules</c>' to do.
/// <see cref="IsPlastunka"/> names her office in its feminine form.
/// </summary>
public sealed record MemberLookupRowModel(
    Guid MemberKey,
    Guid? UserKey,
    string FirstName,
    string? MiddleName,
    string LastName,
    string? ProfilePhotoBlobName,
    OfficeModel? Office,
    bool IsPlastunka = false);

/// <summary>
/// Which of a kurin's people a caller needs: these members, everyone in these гуртки, and the
/// people behind these accounts — answered in one read, instead of the whole kurin for a few names.
/// </summary>
public sealed record MemberSelectionModel(
    IReadOnlyCollection<Guid> MemberKeys,
    IReadOnlyCollection<Guid> GroupKeys,
    IReadOnlyCollection<Guid> AccountKeys)
{
    public static readonly MemberSelectionModel None = new([], [], []);

    public bool IsEmpty => MemberKeys.Count == 0 && GroupKeys.Count == 0 && AccountKeys.Count == 0;
}

/// <summary>
/// One membership as the archive corrects or deletes it: whose it is, its гурток now, its kind and
/// when it ran. A null end is a membership still running.
/// </summary>
public sealed record MembershipPeriodModel(
    Guid MembershipKey,
    Guid MemberKey,
    Guid? GroupKey,
    MembershipKind Kind,
    DateTime JoinedAtUtc,
    DateTime? LeftAtUtc);

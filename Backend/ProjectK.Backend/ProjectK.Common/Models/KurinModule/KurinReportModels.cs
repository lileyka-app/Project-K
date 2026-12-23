using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Enums.ProbesAndBadgesModule;
using ProjectK.Common.Enums.Shared;

namespace ProjectK.Common.Models.KurinModule;

public sealed record KurinReportAwardModel(
    MemberAwardLevel? Level,
    string LevelLabel,
    DateTime DateAcquired,
    string? Note,
    BadgeProgressStatus Status,
    string StatusLabel);

public sealed record KurinReportBadgeModel(
    string BadgeId,
    string BadgeTitle,
    BadgeProgressStatus Status,
    string StatusLabel,
    DateTime? ReviewedAtUtc,
    string? ReviewedByName,
    string? ReviewedByRole);

/// <summary>Everything the kurin report prints, read once.</summary>
/// <param name="Staff">
/// The кадра виховників, by the rule in <c>KurinRosterRules</c> — the same rule the реєстр splits on.
/// </param>
/// <param name="Youth">Everyone else in the kurin. Together with <paramref name="Staff"/> this is the whole склад.</param>
/// <param name="LevelTally">How many юнаки stand at each ступінь of this kurin's ladder.</param>
/// <param name="Members">
/// Everyone, staff included, in one list — this is what the per-person картотека pages are built
/// from, and кадра gets a картотека like anyone else.
/// </param>
/// <param name="ShowsTags">Whether the kurin uses tags, so the report has a place for them.</param>
public sealed record KurinReportDataModel(
    KurinReportHeaderModel Header,
    KurinReportKurinModel Kurin,
    IReadOnlyList<KurinReportGroupModel> Groups,
    IReadOnlyList<KurinReportMemberModel> Staff,
    IReadOnlyList<KurinReportMemberModel> Youth,
    IReadOnlyList<KurinReportLevelCountModel> LevelTally,
    IReadOnlyList<KurinReportMemberModel> Members,
    bool ShowsTags);

public sealed record KurinReportGroupMemberModel(
    Guid MemberKey,
    string FullName,
    string Email,
    string? PhoneNumber,
    PlastLevel? LatestPlastLevel,
    bool IsPlastunka = false);

public sealed record KurinReportGroupModel(
    Guid GroupKey,
    string Name,
    string? Description,
    string? SilhouetteUrl,
    byte[]? SilhouetteBytes,
    IReadOnlyList<string> MentorNames,
    IReadOnlyList<KurinReportGroupMemberModel> Members);

public sealed record KurinReportHeaderModel(
    DateTime GeneratedAtUtc,
    string GeneratedByName,
    string? GeneratedByEmail,
    string BackendVersion,
    // Null for a release published without a code name; the footer then prints the version alone.
    string? BackendCodename);

public sealed record KurinReportKurinModel(
    Guid KurinKey,
    int? Number,
    string? Stanytsia,
    string? RegionOrCountry,
    string? NamedAfter,
    string? Description,
    string? SeniorBranches = null)
{
    /// <summary>A УСП or УПС kurin: named by its own name and its гілки, with no УПЮ number plate.</summary>
    public bool IsSenior => SeniorBranches is not null;
}

/// <summary>One row of the чисельність table: a ступінь and how many юнаки stand at it.</summary>
public sealed record KurinReportLevelCountModel(string Label, int Count);

/// <summary>One person's page of the kurin report.</summary>
/// <param name="MentoredGroupNames">The гуртки this person runs as виховник. Empty for a юнак.</param>
/// <param name="Tags">The kurin's tags on this person, by name. Empty when the kurin has tags off.</param>
/// <param name="IsPlastunka">A пластунка: her ступінь is printed in its feminine form.</param>
public sealed record KurinReportMemberModel(
    Guid MemberKey,
    Guid? UserKey,
    Guid? GroupKey,
    string? GroupName,
    string FullName,
    string Initials,
    string Email,
    string PhoneNumber,
    DateOnly DateOfBirth,
    string? Address,
    string? School,
    string? ProfilePhotoUrl,
    byte[]? ProfilePhotoBytes,
    PlastLevel? LatestPlastLevel,
    IReadOnlyList<string> MentoredGroupNames,
    IReadOnlyList<KurinReportPlastLevelModel> PlastLevels,
    IReadOnlyList<KurinReportProbeModel> Probes,
    IReadOnlyList<KurinReportBadgeModel> ConfirmedBadges,
    IReadOnlyList<KurinReportWarningModel> ActiveWarnings,
    IReadOnlyList<KurinReportAwardModel> Awards,
    IReadOnlyList<KurinReportOfficeModel> LeadershipHistory,
    IReadOnlyList<string> Tags,
    bool IsPlastunka = false);

public sealed record KurinReportOfficeModel(
    LeadershipType Type,
    string TypeLabel,
    OfficeRole Role,
    string RoleLabel,
    string? ScopeName,
    DateOnly StartDate,
    DateOnly? EndDate);

/// <summary>The rendered звіт куреня and the name it is downloaded under.</summary>
public sealed record KurinReportPdfModel(byte[] Content, string FileName);

public sealed record KurinReportPlastLevelModel(PlastLevel PlastLevel, DateOnly DateAchieved);

public sealed record KurinReportProbeModel(
    string ProbeId,
    string ProbeTitle,
    ProbeProgressStatus Status,
    string StatusLabel,
    DateTime? CompletedAtUtc,
    string? CompletedByName,
    DateTime? VerifiedAtUtc,
    string? VerifiedByName);

/// <summary>A відзначення as the report reads it, in whatever state it stands.</summary>
public sealed record KurinReportSourceAwardModel(
    MemberAwardLevel? Level,
    string? CatalogId,
    DateTime DateAcquired,
    string? Note,
    BadgeProgressStatus Status);

/// <summary>
/// Everything the report is assembled from, read in one pass. The people, their memberships and the
/// впорядники come as values, not as the member module's entities. What people have earned is not
/// here: that belongs to the probes and вмілості module and is asked of it through
/// <c>IMemberProgressDirectory</c>.
/// </summary>
public sealed record KurinReportSourceDataModel(
    Kurin Kurin,
    IReadOnlyList<Group> Groups,
    IReadOnlyList<KurinReportSourceMentorModel> MentorAssignments,
    IReadOnlyList<KurinReportSourceMemberModel> Members,
    IReadOnlyDictionary<Guid, AppUser> UsersByKey,
    IReadOnlyDictionary<Guid, KurinMembershipModel> MembershipByMemberKey);

/// <summary>
/// A person as the kurin's report reads them: their record, ступені, перестороги, відзначення and
/// offices, every kurin's alike. Values only, so the report never holds the member module's entities.
/// </summary>
public sealed record KurinReportSourceMemberModel(
    Guid MemberKey,
    Guid? UserKey,
    string FirstName,
    string? MiddleName,
    string LastName,
    string Email,
    string PhoneNumber,
    DateOnly DateOfBirth,
    string? Address,
    string? School,
    string? ProfilePhotoBlobName,
    PlastLevel? LatestPlastLevel,
    IReadOnlyList<KurinReportPlastLevelModel> Levels,
    IReadOnlyList<KurinReportSourceWarningModel> Warnings,
    IReadOnlyList<KurinReportSourceAwardModel> Awards,
    IReadOnlyList<KurinReportSourceOfficeModel> Offices,
    bool IsPlastunka = false);

/// <summary>A впорядник's assignment to one of the kurin's гуртки, by their account.</summary>
public sealed record KurinReportSourceMentorModel(Guid MentorUserKey, Guid GroupKey, DateTime? RevokedAtUtc);

/// <summary>
/// One term a person held in a провід, with the провід it was in: its kind, where it sits, its own
/// name and when it closed. <see cref="StartDate"/> and <see cref="EndDate"/> are the term's own.
/// </summary>
public sealed record KurinReportSourceOfficeModel(
    LeadershipType Type,
    Guid? KurinKey,
    Guid? GroupKey,
    string? Name,
    DateOnly? OfficeEndDate,
    OfficeRole Role,
    DateOnly StartDate,
    DateOnly? EndDate);

/// <summary>A пересторога as the report reads it, revoked and expired ones included.</summary>
public sealed record KurinReportSourceWarningModel(
    MemberWarningLevel Level,
    DateTime IssuedAtUtc,
    DateTime ExpiresAtUtc,
    DateTime? RevokedAtUtc);

public sealed record KurinReportWarningModel(
    MemberWarningLevel Level,
    string LevelLabel,
    DateTime IssuedAtUtc,
    DateTime ExpiresAtUtc,
    bool IsRevoked);

using ProjectK.Common.Enums.ProbesAndBadgesModule;

namespace ProjectK.Common.Dtos.ProbesAndBadgesModule;

/// <summary>One project of the third probe, laid out as the УПЮ template asks.</summary>
/// <param name="Description">Markdown, like the goal, plan and results; pictures are
/// <c>project-image:{key}</c>, their links in <paramref name="Images"/>.</param>
public sealed record ProbeProjectDto(
    Guid ProjectKey,
    string Title,
    ProbeProjectArea? Area,
    IReadOnlyList<ProbeProjectReach> Reach,
    bool IsShared,
    string? SharedWith,
    bool IsSpare,
    DateOnly? StartsOn,
    DateOnly? EndsOn,
    string? Location,
    string? CommandantName,
    string? CommandantContact,
    string Description,
    string Goal,
    string Plan,
    string Results,
    DateTime? ApprovedAtUtc,
    string? ApprovedByName,
    DateTime? CompletedAtUtc,
    string? CompletedByName,
    string? CommandantComment,
    DateTime UpdatedAtUtc,
    string? UpdatedByName,
    IReadOnlyList<ProbeProjectImageDto> Images);

/// <summary>A picture of a project.</summary>
/// <param name="Url">A signed link that expires; never store it, store the key.</param>
public sealed record ProbeProjectImageDto(Guid ImageKey, string Url);

/// <summary>The limits as numbers, so a client says the same thing the server enforces.</summary>
public sealed record ProbeProjectLimitsDto(
    int MaxMainProjects,
    int MaxSpareProjects,
    int MaxSharedMainProjects,
    int MaxImagesPerProject,
    long MaxImageBytes,
    long MaxCertificateBytes,
    long MaxStoredBytes,
    int MaxTextLength,
    int RequiredBadges,
    int YouthEndsAtAge);

/// <summary>
/// A saved project: <see cref="ProjectKey"/> so a client can upload into a new one, and the whole
/// «Третя проба» tab after the save.
/// </summary>
public sealed record ProbeProjectSavedDto(Guid ProjectKey, ThirdProbeDto Tab);

/// <summary>A вмілість the person holds, confirmed.</summary>
/// <param name="DuringProbe">Confirmed on or after the day the third probe opened.</param>
public sealed record ThirdProbeBadgeDto(
    string BadgeId,
    string Title,
    string? ImagePath,
    string? Specialization,
    DateTime? ConfirmedAtUtc,
    bool DuringProbe);

/// <summary>The camp посвідка attached to the third probe.</summary>
/// <param name="Url">A signed link that expires.</param>
public sealed record ThirdProbeCertificateDto(string Url, string ContentType, string? FileName);

/// <summary>Everything the «Третя проба» tab shows.</summary>
/// <param name="IsProjectProbe">Whether the probe stands at the third place of the person's line.
/// Only that one has a file and projects; for any other the rest is empty.</param>
/// <param name="CanEdit">The person themself, or whoever the kurin lets sign their probe.</param>
/// <param name="CanSign">May confirm the reflection, a project's start and its completion, and set the stages.</param>
/// <param name="CanUnsign">May take such a confirmation back.</param>
public sealed record ThirdProbeDto(
    bool IsProjectProbe,
    bool CanEdit,
    bool CanSign,
    bool CanUnsign,
    ThirdProbeFileDto? File,
    IReadOnlyList<ProbeProjectDto> Projects,
    IReadOnlyList<ThirdProbeBadgeDto> Badges,
    ProbeProjectLimitsDto Limits,
    ThirdProbeMentorOptionsDto? MentorOptions = null);

/// <summary>The third probe's file as the person writes it, with the stages and what its files take.</summary>
/// <param name="OpenedOn">The day the probe opened, or else the day the previous probe was closed.</param>
/// <param name="OpenedOnIsDerived">True when <paramref name="OpenedOn"/> was taken from the previous probe.</param>
/// <param name="StoredBytes">What the person's pictures and посвідка take, counted against the cap.</param>
public sealed record ThirdProbeFileDto(
    DateOnly? OpenedOn,
    bool OpenedOnIsDerived,
    string? MentorZvyazkovyi,
    string? MentorVporiadnyk,
    string? MentorReferent,
    DateOnly? ReflectionOn,
    string? ReflectionWith,
    DateTime? ReflectionConfirmedAtUtc,
    string? ReflectionConfirmedByName,
    ThirdProbeCampKind? CampKind,
    string? CampName,
    DateOnly? CampFrom,
    DateOnly? CampTo,
    ThirdProbeCertificateDto? CampCertificate,
    string? PhysicalBadgeId,
    string Resume,
    ThirdProbeStagesDto Stages,
    long StoredBytes,
    DateTime? UpdatedAtUtc,
    string? UpdatedByName);

/// <summary>
/// Whom the file may name as its Звʼязковий and впорядник: the Звʼязкові of the person's kurin and
/// the впорядники of their гурток first, then of the kurin. Names only; sent to whoever may write it.
/// </summary>
public sealed record ThirdProbeMentorOptionsDto(IReadOnlyList<string> Zvyazkovi, IReadOnlyList<string> Vporiadnyky);

/// <summary>
/// One third-prober as the referent's tool in Lilejka will read them (`GET api/kurin/{kurinKey}/third-probers`):
/// who, which probe, the stages, and how far the requirements are. Fields are added, never renamed,
/// so that tool can be built on top of this list.
/// </summary>
public sealed record ThirdProberStatusDto(
    Guid MemberKey,
    string FirstName,
    string LastName,
    string ProbeId,
    ThirdProbeStagesDto Stages,
    int MainProjects,
    int CompletedProjects,
    int BadgesDuringProbe,
    bool HasCamp,
    bool HasResume,
    bool ReflectionConfirmed);

/// <summary>
/// The stages the referent of the third probe tracks, each the day it happened; null until then.
/// The same shape travels to the referent's own tool (<see cref="ThirdProberStatusDto"/>).
/// </summary>
public sealed record ThirdProbeStagesDto(
    DateOnly? MotivationLetterOn,
    DateOnly? SelfReflectionOn,
    DateOnly? ApplicationSubmittedOn,
    DateOnly? OpenedOn,
    DateOnly? RecommendedOn,
    DateOnly? ClosingSubmittedOn,
    DateOnly? NamedOn,
    DateOnly? FrozenOn,
    DateOnly? ArchivedOn,
    DateTime? UpdatedAtUtc,
    string? UpdatedByName);

/// <summary>A project marked done, with what its комендант said.</summary>
public class CompleteProbeProjectRequest
{
    public string? CommandantComment { get; set; }
}

/// <summary>A third-probe project, laid out as the УПЮ template asks.</summary>
public class SaveProbeProjectRequest
{
    public string? Title { get; set; }
    public ProbeProjectArea? Area { get; set; }
    public List<ProbeProjectReach>? Reach { get; set; }
    public bool IsShared { get; set; }
    public string? SharedWith { get; set; }
    public DateOnly? StartsOn { get; set; }
    public DateOnly? EndsOn { get; set; }
    public string? Location { get; set; }
    public string? CommandantName { get; set; }
    public string? CommandantContact { get; set; }

    /// <summary>Markdown, like Goal, Plan and Results; pictures as <c>![…](project-image:{key})</c>.</summary>
    public string? Description { get; set; }
    public string? Goal { get; set; }
    public string? Plan { get; set; }
    public string? Results { get; set; }
}

/// <summary>The third-probe file as the person writes it; confirmations and stages go their own way.</summary>
public class SaveThirdProbeFileRequest
{
    public string? MentorZvyazkovyi { get; set; }
    public string? MentorVporiadnyk { get; set; }
    public string? MentorReferent { get; set; }
    public DateOnly? ReflectionOn { get; set; }
    public string? ReflectionWith { get; set; }
    public ThirdProbeCampKind? CampKind { get; set; }
    public string? CampName { get; set; }
    public DateOnly? CampFrom { get; set; }
    public DateOnly? CampTo { get; set; }
    public string? PhysicalBadgeId { get; set; }
    public string? Resume { get; set; }
}

/// <summary>The referent's stages, each the day it happened; a null clears it.</summary>
public class SetThirdProbeStagesRequest
{
    public DateOnly? MotivationLetterOn { get; set; }
    public DateOnly? SelfReflectionOn { get; set; }
    public DateOnly? ApplicationSubmittedOn { get; set; }
    public DateOnly? OpenedOn { get; set; }
    public DateOnly? RecommendedOn { get; set; }
    public DateOnly? ClosingSubmittedOn { get; set; }
    public DateOnly? NamedOn { get; set; }
    public DateOnly? FrozenOn { get; set; }
    public DateOnly? ArchivedOn { get; set; }
}

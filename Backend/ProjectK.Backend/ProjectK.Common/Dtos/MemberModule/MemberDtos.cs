using System.ComponentModel.DataAnnotations;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.MemberModule;

namespace ProjectK.Common.Dtos.MemberModule;

/// <summary>
/// What the caller may do to one member under the kurin's policy, so a client shows the buttons the
/// server would accept and no others. Levels are listed, because a policy may give the first
/// пересторога and keep the third.
/// </summary>
/// <param name="Warnings">Перестороги.</param>
/// <param name="Awards">Відзначення.</param>
/// <param name="Probes">Проби.</param>
/// <param name="Badges">Вмілості.</param>
/// <param name="Journal">Whether the caller may read this member's entries in the Журнал дій.</param>
/// <param name="Dues">Whether the caller may read this member's вкладка, so a card does not ask for it in vain.</param>
public sealed record MemberAbilitiesDto(
    WarningAbilitiesDto Warnings,
    AwardAbilitiesDto Awards,
    ProbeAbilitiesDto Probes,
    BadgeAbilitiesDto Badges,
    bool Journal,
    bool Dues);

/// <summary>
/// A person's archive box. The index says which folders there are and how full each one is; a folder
/// is filled in only if it was asked for, and is null otherwise — so a caller reading one thing does
/// not pay for the rest, and a caller reading everything does it in one request.
/// </summary>
public sealed record MemberDossierDto(
    MemberDossierProfileDto Profile,
    IReadOnlyCollection<MemberDossierFolderDto> Folders,
    IReadOnlyCollection<MembershipDto>? Memberships,
    IReadOnlyCollection<OfficeDto>? Offices,
    IReadOnlyCollection<PlastLevelHistoryDto>? Levels,
    IReadOnlyCollection<MemberAwardDto>? Awards,
    IReadOnlyCollection<MemberWarningDto>? Warnings,
    MemberProgressDto? Progress);

/// <summary>
/// One folder on the shelf: what it is called and how much is in it. The index is answered without
/// opening anything, so a caller can see what a person has before deciding what to read.
/// </summary>
public sealed record MemberDossierFolderDto(string Name, int Count);

/// <summary>
/// The cover of the box: who the person is, and nothing that needs permission of its own. The
/// private details of a profile — address, school — stay with <c>GET api/member/{key}</c>, which
/// already decides who may see them; repeating that decision here would mean repeating a security
/// rule in two places. The two it does carry follow the same rules: the date of birth goes through
/// the kurin's mask, and the public code is told only to its owner.
/// </summary>
public sealed record MemberDossierProfileDto(
    Guid MemberKey,
    string? PublicId,
    Guid? UserKey,
    string FirstName,
    string? MiddleName,
    string LastName,
    DateOnly? DateOfBirth,
    string? ProfilePhotoUrl,
    PlastLevel? LatestPlastLevel,
    MemberProfileVerificationStatus VerificationStatus,
    DateTime? VerifiedAtUtc,
    bool IsPlastunka = false);

/// <summary>
/// A person as a card or a roster shows them. The members every read fills are <c>required</c>;
/// the rest are filled afterwards by whoever knows them — the placement, the mask, the tags.
/// </summary>
public sealed record MemberDto : IParentContactsModel, IMemberPersonalDataModel, ICardExtrasModel
{
    public required Guid MemberKey { get; set; }

    /// <summary>
    /// The code a person hands to another kurin's провід so it can take them in. Only ever filled
    /// in for the person themselves — <c>MemberMapping.MaskFor</c> clears it for everyone else.
    /// </summary>
    public string? PublicId { get; set; }
    public Guid GroupKey { get; set; }

    /// <summary>
    /// The гурток's name, when the read knew it. Null from reads that answer about one person
    /// rather than a placement — the card already shows the гурток from the membership block.
    /// </summary>
    public string? GroupName { get; set; }
    public Guid KurinKey { get; set; }

    /// <summary>
    /// Whether they are в кадрі виховників of the kurin this read was about. Filled by list
    /// reads; a read about one person leaves it false, because standing is a property of a
    /// placement and there is no placement in view.
    /// </summary>
    public bool IsStaff { get; set; }

    /// <summary>
    /// The гуртки they run as виховник in that kurin, by name. Empty for a юнак. Filled by list
    /// reads and by the read of one person, for the kurin that person is seen in.
    /// </summary>
    public ICollection<string> MentoredGroupNames { get; set; } = [];

    /// <summary>The same гуртки with their keys, so the card can open them. Filled only by the read of one person.</summary>
    public ICollection<GroupRefDto> MentoredGroups { get; set; } = [];
    public required Guid? UserKey { get; set; }

    /// <summary>
    /// Where their account stands — whether the invitation is still waiting to be accepted. Filled
    /// only by the read of one person, and only for whoever may edit them.
    /// </summary>
    public OnboardingStatus? AccountStatus { get; set; }

    /// <summary>
    /// The kurin's tags on this person that the viewer may see. Empty when the kurin has tags off.
    /// The tags themselves come from <c>GET api/kurin/{kurinKey}/tags</c>.
    /// </summary>
    public ICollection<Guid> TagKeys { get; set; } = [];

    /// <summary>
    /// Whether the invitation letter this write was due to send went out. Null when the write sent
    /// none; false means the account stands but the letter has to be sent again.
    /// </summary>
    public bool? InvitationSent { get; set; }
    public string? UserRole { get; set; }
    public required string FirstName { get; set; }
    public required string? MiddleName { get; set; }
    public required string LastName { get; set; }
    public required string Email { get; set; }
    public required string PhoneNumber { get; set; }
    public required DateOnly? DateOfBirth { get; set; }

    /// <inheritdoc />
    public string? Birthday { get; set; }

    /// <inheritdoc />
    public IReadOnlyList<string> HiddenData { get; set; } = [];
    public required string? Address { get; set; }
    public required string? School { get; set; }
    public string? MotherFirstName { get; set; }
    public string? MotherLastName { get; set; }
    public string? MotherPhone { get; set; }
    public string? FatherFirstName { get; set; }
    public string? FatherLastName { get; set; }
    public string? FatherPhone { get; set; }

    /// <summary>Values of the край's own card fields, by key; empty when the viewer may not see them.</summary>
    public IDictionary<string, string> CardExtras { get; set; } = new Dictionary<string, string>();
    public required PlastLevel? LatestPlastLevel { get; set; }

    /// <summary>A пластунка rather than a пластун: her ступінь, roles and standing read in the feminine form.</summary>
    public bool IsPlastunka { get; set; }

    /// <summary>
    /// The person's улад in the kurin this read was about: their confirmed ступені, else that kurin's
    /// гілка (<c>UladRules</c>). What the card renders youth or senior by. Filled only by the read of one person.
    /// </summary>
    public Ulad Ulad { get; set; }

    /// <summary>Whether the person is 18 or older today; false without a date of birth. Filled only by the read of one person.</summary>
    public bool IsAdult { get; set; }
    public required ICollection<PlastLevelHistoryDto> PlastLevelHistories { get; set; }
    public required ICollection<OfficeDto> LeadershipHistories { get; set; }
    public required ICollection<MemberWarningDto> Warnings { get; set; }
    public ICollection<MemberAwardDto> Awards { get; set; } = [];
    public required string? ProfilePhotoUrl { get; set; }
    public required MemberProfileVerificationStatus ProfileVerificationStatus { get; set; }
    public required DateTime? ProfileVerifiedAtUtc { get; set; }
    public required Guid? ProfileVerifiedByUserKey { get; set; }
    public required string? ProfileVerificationNote { get; set; }
}

public class MemberLookupDto
{
    public Guid MemberKey { get; set; }
    public Guid? UserKey { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = string.Empty;
    public string? UserRole { get; set; }
    public MemberProfileVerificationStatus ProfileVerificationStatus { get; set; }
    public DateTime? ProfileVerifiedAtUtc { get; set; }
    public Guid? ProfileVerifiedByUserKey { get; set; }
    public string? ProfileVerificationNote { get; set; }

    /// <summary>A пластунка rather than a пластун: her role reads in the feminine form.</summary>
    public bool IsPlastunka { get; set; }

    /// <summary>A signed link to the person's photo, or null when they have none.</summary>
    public string? ProfilePhotoUrl { get; set; }

    /// <summary>
    /// The stored blob behind <see cref="ProfilePhotoUrl"/>. Repositories cannot sign links, so they
    /// fill this and the handler turns it into the link; it never reaches the client.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string? ProfilePhotoBlobName { get; set; }
}

public class OfficeDto
{
    public Guid LeadershipHistoryKey { get; set; }
    public Guid MemberKey { get; set; }
    public Guid LeadershipKey { get; set; }
    public OfficeRole Role { get; set; }
    public LeadershipType? LeadershipType { get; set; }
    public string? GroupName { get; set; }

    /// <summary>
    /// The kurin the office is in — its own for a курінний провід or КВ, its гурток's for a
    /// гуртковий. A card reads offices from every kurin the person stands in; this says which is
    /// whose, so each is shown in its kurin and named by that kurin's own role names.
    /// </summary>
    public Guid? KurinKey { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
}

/// <summary>What the viewer may do with this person's probes.</summary>
/// <param name="Sign">Sign points, complete and verify.</param>
/// <param name="Unsign">Remove a signature, take a проба back from verified.</param>
public sealed record ProbeAbilitiesDto(bool Sign, bool Unsign);

public class PlastLevelHistoryDto
{
    public Guid? MemberKey { get; set; }
    public Guid? PlastLevelHistoryKey { get; set; }
    public PlastLevel PlastLevel { get; set; }
    public DateOnly DateAchieved { get; set; }

    /// <summary>A пластунка's ступінь rather than a пластун's (see <c>PlastLevelHistory.IsPlastunka</c>).</summary>
    public bool IsPlastunka { get; set; }

    /// <summary>The ступінь in the catalogue, for its name and відзнака; null for the day of joining. Read only.</summary>
    public string? CatalogId { get; set; }

    /// <summary>
    /// A senior ступінь the person entered for themselves, waiting for the Звʼязковий; it counts for
    /// nothing until then. Read only: a write keeps the stored state.
    /// </summary>
    public bool AwaitsConfirmation { get; set; }
}

public sealed class VerifyMemberProfileRequest
{
    [MaxLength(1000)]
    public string? Note { get; set; }
}

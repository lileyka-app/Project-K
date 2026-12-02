using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Rules.MemberModule;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.Common.Models.MemberModule;

/// <summary>The person behind the token: who they are, their ступені, and where they stand now.</summary>
/// <param name="UserKey">The account behind the token.</param>
/// <param name="Person">Who they are.</param>
/// <param name="Levels">The ступені that count: one awaiting the Звʼязковий's confirmation is not among them.</param>
/// <param name="Memberships">The memberships they hold now.</param>
/// <param name="BornOn">Their date of birth; null when it was never written down.</param>
public sealed record CurrentMemberModel(
    Guid UserKey,
    MemberSummaryModel Person,
    IReadOnlyList<PlastLevel> Levels,
    IReadOnlyList<MembershipDto> Memberships,
    DateOnly? BornOn = null)
{
    /// <summary>Whether the youth programme — проби, вмілості, точкування — is theirs in this kurin. The rule the card draws by.</summary>
    public bool HasYouthProgramIn(MembershipDto membership) =>
        PlastLevelRules.PersonalUlad(Levels, membership.Branch) == Ulad.UPYu;

    /// <summary>Whether it is theirs anywhere they stand.</summary>
    public bool HasYouthProgram => Memberships.Any(HasYouthProgramIn);

    /// <summary>Their улад across the kurins they stand in (<see cref="UladRules"/>).</summary>
    public Ulad Ulad => UladRules.Of(Levels, Memberships.Select(m => m.Branch));

    /// <summary>Whether they are an adult on <paramref name="today"/> (<see cref="SeniorStandingRules"/>).</summary>
    public bool IsAdultOn(DateOnly today) => SeniorStandingRules.IsAdult(BornOn, today);
}

/// <summary>
/// A shape that carries a person's personal data out of the API, so <see cref="MemberFieldMaskModel"/>
/// can blank what the viewer may not see. A shape that also carries the parents' contacts says so
/// with <see cref="IParentContactsModel"/>, and one that carries the край's own fields with
/// <see cref="ICardExtrasModel"/>.
/// </summary>
public interface IMemberPersonalDataModel
{
    string Email { get; set; }

    string PhoneNumber { get; set; }

    DateOnly? DateOfBirth { get; set; }

    /// <summary>The day and month of birth as <c>MM-dd</c>, without the year. Filled by the mask.</summary>
    string? Birthday { get; set; }

    string? Address { get; set; }

    string? School { get; set; }

    /// <summary>
    /// The groups of <see cref="MemberDataFieldRules"/> blanked for this viewer, by name, so a client can
    /// say «Приховано» instead of «Не вказано». Filled by the mask.
    /// </summary>
    IReadOnlyList<string> HiddenData { get; set; }
}

/// <summary>
/// A person a roster brings in whom the system has never seen: what the file said about them, and
/// the kurin and гурток they are placed in. <paramref name="GroupKey"/> is null only when the
/// гурток does not exist yet.
/// </summary>
public sealed record ImportedMemberModel(
    Guid KurinKey,
    Guid? GroupKey,
    string FirstName,
    string MiddleName,
    string LastName,
    string Email,
    string PhoneNumber,
    DateOnly DateOfBirth,
    string? Address,
    string? School,
    IReadOnlyList<PlastLevelHistoryDto> PlastLevelHistories);

/// <summary>A member's parents' contacts: the mother's and the father's name and phone.</summary>
public interface IParentContactsModel
{
    string? MotherFirstName { get; set; }
    string? MotherLastName { get; set; }
    string? MotherPhone { get; set; }
    string? FatherFirstName { get; set; }
    string? FatherLastName { get; set; }
    string? FatherPhone { get; set; }
}

/// <summary>
/// An account opened for a member, and whether the letter inviting them to it actually went out.
/// The account stands either way; a letter that did not go can be sent again from the member.
/// </summary>
public sealed record MemberAccountInvitationModel(Guid UserKey, bool Sent);

/// <summary>
/// Whether a member exists and which account it is linked to. The account flow needs both before it
/// writes anything, and neither is worth loading the member's whole graph for.
/// </summary>
public sealed record MemberAccountLinkModel(Guid MemberKey, Guid? UserKey);

/// <summary>One row of <see cref="MemberDataFieldRules"/>.</summary>
/// <param name="Group">The group.</param>
/// <param name="Name">How the group is named to clients in <c>hiddenData</c>.</param>
/// <param name="Capability">The capability of the kurin's policy that shows it.</param>
/// <param name="Fields">The response fields it covers, by their JSON names.</param>
public sealed record MemberDataGroupInfoModel(
    MemberDataGroup Group,
    string Name,
    KurinCapability Capability,
    IReadOnlyList<string> Fields);

/// <summary>
/// What one viewer may see of other people's data, worked out once from the kurin's policy: for each
/// group of <see cref="MemberDataFieldRules"/> how far it reaches, and which гуртки count as theirs.
/// Every read that hands a person's data out passes it through <see cref="Apply"/>; every write
/// keeps the groups <see cref="HiddenFrom"/> names as they are stored.
/// <para>
/// A person always sees their own data. The birthday is part of the date of birth, so whoever sees
/// the date sees the birthday too.
/// </para>
/// </summary>
public sealed class MemberFieldMaskModel
{
    private readonly IReadOnlyDictionary<MemberDataGroup, CapabilityScope> _reach;
    private readonly HashSet<Guid> _ownGroupKeys;

    /// <summary>A mask for one viewer.</summary>
    /// <param name="viewerUserKey">The viewer's account; their own record is never masked.</param>
    /// <param name="reach">How far each group reaches; a group left out reaches nobody.</param>
    /// <param name="ownGroupKeys">The гуртки an <see cref="CapabilityScope.OwnGroup"/> reach covers.</param>
    public MemberFieldMaskModel(
        Guid? viewerUserKey,
        IReadOnlyDictionary<MemberDataGroup, CapabilityScope> reach,
        IEnumerable<Guid> ownGroupKeys)
    {
        ViewerUserKey = viewerUserKey;
        _reach = reach;
        _ownGroupKeys = ownGroupKeys.ToHashSet();
    }

    /// <summary>A mask that hides nothing: for readers the policy does not apply to.</summary>
    public static MemberFieldMaskModel ShowsEverything { get; } = new(
        null,
        MemberDataFieldRules.All.ToDictionary(info => info.Group, _ => CapabilityScope.Kurin),
        []);

    /// <summary>The viewer's account.</summary>
    public Guid? ViewerUserKey { get; }

    /// <summary>Whether the person behind <paramref name="memberUserKey"/> is the viewer.</summary>
    public bool IsSelf(Guid? memberUserKey) =>
        memberUserKey.HasValue && ViewerUserKey.HasValue && memberUserKey.Value == ViewerUserKey.Value;

    /// <summary>Whether the viewer sees <paramref name="group"/> of a person placed in <paramref name="memberGroupKey"/>.</summary>
    public bool Shows(MemberDataGroup group, Guid? memberUserKey, Guid? memberGroupKey)
    {
        if (IsSelf(memberUserKey) || Reaches(group, memberGroupKey))
        {
            return true;
        }

        return group == MemberDataGroup.Birthday && Reaches(MemberDataGroup.BirthDate, memberGroupKey);
    }

    /// <summary>
    /// The groups the viewer does not see of this person. A write by the viewer keeps these as
    /// stored: a form that showed «Приховано» cannot be allowed to wipe what it never had.
    /// </summary>
    public IReadOnlySet<MemberDataGroup> HiddenFrom(Guid? memberUserKey, Guid? memberGroupKey) =>
        MemberDataFieldRules.All
            .Select(info => info.Group)
            .Where(group => !Shows(group, memberUserKey, memberGroupKey))
            .ToHashSet();

    /// <summary>
    /// Fills the birthday, blanks every group the viewer does not see and names those groups in
    /// <see cref="IMemberPersonalDataModel.HiddenData"/>.
    /// </summary>
    public void Apply(IMemberPersonalDataModel target, Guid? memberUserKey, Guid? memberGroupKey)
    {
        target.Birthday = MemberDataFieldRules.BirthdayOf(target.DateOfBirth);

        var hidden = HiddenFrom(memberUserKey, memberGroupKey);
        foreach (var group in hidden)
        {
            MemberDataFieldRules.Hide(target, group);
        }

        target.HiddenData = MemberDataFieldRules.All
            .Where(info => hidden.Contains(info.Group))
            .Select(info => info.Name)
            .ToList();
    }

    private bool Reaches(MemberDataGroup group, Guid? memberGroupKey) =>
        _reach.GetValueOrDefault(group) switch
        {
            CapabilityScope.Kurin => true,
            CapabilityScope.OwnGroup => memberGroupKey.HasValue && _ownGroupKeys.Contains(memberGroupKey.Value),
            _ => false
        };
}

/// <summary>
/// The person behind a freshly activated account, as the account knows them. Used only when an
/// account arrives without a member record and one has to be opened for it.
/// </summary>
public sealed record MemberForAccountModel(
    Guid UserKey,
    string Email,
    string FirstName,
    string LastName,
    string PhoneNumber,
    DateOnly DateOfBirth,
    Guid KurinKey);

/// <summary>
/// Just enough of a person to tell whether a row of someone else's roster is already them. Not a
/// summary and not a card: this exists for matching, and every field on it is one people are matched
/// by.
/// </summary>
public sealed record MemberIdentityModel(
    Guid MemberKey,
    string FirstName,
    string LastName,
    string Email,
    string PhoneNumber,
    DateOnly DateOfBirth);

/// <summary>
/// What the profile write leaves behind for the steps that run after it: the member it wrote, whether
/// it was newly created, and the photo it replaced — the callers of those steps have no other way to
/// know, because each runs as its own use case. <paramref name="AccountEmailToFollow"/> says the
/// address changed on a member whose account has to move with it. <paramref name="GroupKey"/> is the
/// гурток they stand in once written, which the response is masked against.
/// </summary>
public sealed record MemberProfileWriteModel(
    Guid MemberKey,
    bool IsCreated,
    bool WasProfileVerifiedCurrent,
    string? PreviousPhotoBlobName,
    bool AccountEmailToFollow = false,
    Guid? GroupKey = null);

/// <summary>
/// What another module is allowed to know about a person: enough to name them and reach their
/// account. Everything else — the profile, the levels, the verification — stays inside the member's
/// own module and is read through its own use cases. Where the person stands is the kurin's to say
/// (<c>IMembershipDirectory</c>), not the person's. <see cref="IsPlastunka"/> lets a module name her
/// role in the feminine form.
/// </summary>
public sealed record MemberSummaryModel(
    Guid MemberKey,
    Guid? UserKey,
    string FirstName,
    string LastName,
    string Email,
    string? ProfilePhotoBlobName,
    bool IsPlastunka = false)
{
    /// <summary>The person's name as it is shown, empty when neither part is set.</summary>
    public string FullName => NameRules.FirstLast(FirstName, LastName);
}

/// <summary>
/// One confirmed відзначення and when it was earned: an УПЮ one by <see cref="Level"/>, a senior one
/// by <see cref="CatalogId"/>.
/// </summary>
public sealed record ConfirmedAwardModel(MemberAwardLevel? Level, string? CatalogId, DateTime DateAcquired);

using System.Text.Json.Serialization;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.Common.Enums.IdentityModule;

/// <summary>The section of the settings page a capability sits in.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<CapabilityGroup>))]
public enum CapabilityGroup
{
    /// <summary>Дані юнаків: what of a person's card others see.</summary>
    MemberData,

    /// <summary>Перестороги й відзначення.</summary>
    WarningsAwards,

    /// <summary>Проби й вмілості.</summary>
    ProbesBadges,

    /// <summary>Події й задачі: whom events and tasks may be assigned to.</summary>
    Agenda,

    /// <summary>Журнал дій.</summary>
    Journal,

    /// <summary>Теги: who sees them and who defines and puts them on.</summary>
    Tags
}

/// <summary>How far a capability reaches for one audience. Wider values compare greater.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<CapabilityScope>))]
public enum CapabilityScope
{
    /// <summary>Nobody.</summary>
    None,

    /// <summary>Only the гуртки the person leads.</summary>
    OwnGroup,

    /// <summary>The whole kurin.</summary>
    Kurin
}

/// <summary>The seats the dev role switcher can put an administrator into.</summary>
public enum DevRole
{
    Zvyazkovyi,
    Vykhovnyk,
    Kurinnyi,
    Skarbnyk,
    /// <summary>A member of the kurin with no kurin-wide or КВ office and no гурток to mentor; a гуртковий office is fine.</summary>
    Member
}

/// <summary>
/// One right a kurin sets for itself in «Права й видимість». Stored and sent by name, never by
/// number, so the values may be reordered or extended without touching saved policies.
/// What each one grants lives in <see cref="KurinCapabilityRules"/>.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<KurinCapability>))]
public enum KurinCapability
{
    /// <summary>A member's email and phone.</summary>
    SeeContacts,

    /// <summary>A member's full date of birth, year included.</summary>
    SeeBirthDate,

    /// <summary>The day and month a member was born, without the year.</summary>
    SeeBirthday,

    /// <summary>A member's address and school.</summary>
    SeeAddress,

    /// <summary>The names and phones of a member's parents.</summary>
    SeeParents,

    /// <summary>The extra card fields a край adds.</summary>
    SeeCardExtras,

    /// <summary>Give a first пересторога.</summary>
    GiveWarning1,

    /// <summary>Give a second пересторога.</summary>
    GiveWarning2,

    /// <summary>Give a third пересторога.</summary>
    GiveWarning3,

    /// <summary>Cancel a пересторога someone else gave.</summary>
    CancelWarning,

    /// <summary>Confirm a first-level відзначення.</summary>
    ConfirmAward1,

    /// <summary>Confirm a second-level відзначення.</summary>
    ConfirmAward2,

    /// <summary>Confirm a third-level відзначення.</summary>
    ConfirmAward3,

    /// <summary>Confirm a fourth-level відзначення.</summary>
    ConfirmAward4,

    /// <summary>Delete a confirmed відзначення, or one someone else submitted.</summary>
    RemoveAward,

    /// <summary>Sign probe points, complete and verify a проба.</summary>
    SignProbe,

    /// <summary>Remove a signature and take a проба back from verified.</summary>
    UnsignProbe,

    /// <summary>Confirm or return a вмілість.</summary>
    ReviewBadge,

    /// <summary>Choose which edition of the probe programme a гурток walks.</summary>
    ChooseProbeEdition,

    /// <summary>Assign an event or a task to the whole kurin. Reaches the kurin or nobody.</summary>
    AssignKurin,

    /// <summary>Assign an event or a task to a гурток.</summary>
    AssignGroups,

    /// <summary>Assign an event or a task to one person.</summary>
    AssignMembers,

    /// <summary>Assign an event or a task to a провід: a гурток's, the курінний провід or the КВ.</summary>
    AssignProvid,

    /// <summary>Assign an event or a task to everyone carrying a tag. Reaches the kurin or nobody.</summary>
    AssignTags,

    /// <summary>Read the kurin's Журнал дій.</summary>
    ReadJournal,

    /// <summary>See the tags on people. A person's own tags are the kurin's separate switch.</summary>
    SeeTags,

    /// <summary>Define the kurin's tags and put them on people or take them off.</summary>
    ManageTags
}

/// <summary>
/// A column of the kurin's policy: the people a capability is given to. Offices fold into these
/// in <see cref="PolicyAudienceRules.For"/> only. Declared in the order the settings page shows them.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<PolicyAudience>))]
public enum PolicyAudience
{
    /// <summary>The Звʼязковий. Locked to the whole kurin on everything.</summary>
    Zvyazkovyi,

    /// <summary>Впорядники (КВ виховники).</summary>
    Vykhovnyk,

    /// <summary>Інструктори: the КВ without a гурток of their own.</summary>
    Instruktor,

    /// <summary>The Курінний.</summary>
    Kurinnyy,

    /// <summary>The rest of the курінний провід.</summary>
    KurinProvid,

    /// <summary>A Гуртковий.</summary>
    Hurtkovyy,

    /// <summary>The rest of a гуртковий провід.</summary>
    GroupProvid,

    /// <summary>Every member: the baseline each account carries.</summary>
    Youth
}

public enum ReauthenticationMethod
{
    Password,
    Code
}

public enum ReauthenticationOutcome
{
    Verified,
    Wrong,

    /// <summary>Too many wrong passwords on this account lately; nothing was checked.</summary>
    Paused,

    /// <summary>A code was sent, but the account has no second factor to check it against.</summary>
    NoSecondFactor
}

public enum ResourceAction
{
    Read,
    Create,
    Update,
    Delete,
    Manage
}

public enum ResourceType
{
    Group,
    Member,
    Kurin,
    PlanningSession,
    Leadership,
    MemberWarning,
    MemberAward,
    ProbeProgress,
    BadgeProgress,
    AgendaItem,

    /// <summary>A гурток's вкладка: its box, its operations, its rate. Keyed by the гурток.</summary>
    GroupDues,

    /// <summary>The kurin's own box and rates, and what гуртки hand up. Keyed by the kurin.</summary>
    KurinDues,

    /// <summary>A гурток's точкування: its sheets, its youths' points, what was given by hand. Keyed by the гурток.</summary>
    GroupScore,

    /// <summary>The kurin's точкування: the table of гуртки everyone sees, and its rules. Keyed by the kurin.</summary>
    KurinScore,

    /// <summary>What the КВ scores among themselves, out of the table and out of youths' sight. Keyed by the kurin.</summary>
    KurinScorePrivate,

    /// <summary>A member's email and phone. Keyed by the member; who reads it is the kurin's policy.</summary>
    MemberContacts,

    /// <summary>A member's full date of birth, year included. Keyed by the member.</summary>
    MemberBirthDate,

    /// <summary>The day and month a member was born. Keyed by the member.</summary>
    MemberBirthday,

    /// <summary>A member's address and school. Keyed by the member.</summary>
    MemberAddress,

    /// <summary>A member's parents and how to reach them. Keyed by the member.</summary>
    MemberParents,

    /// <summary>The extra card fields of a member's край. Keyed by the member.</summary>
    MemberExtras,

    /// <summary>The kurin's Журнал дій. Keyed by the kurin.</summary>
    KurinJournal,

    /// <summary>Which edition of the probe programme a гурток walks. Keyed by the гурток.</summary>
    GroupProbeEdition,

    /// <summary>
    /// The kurin's tags and who carries them. Read is seeing the tags on people; Update is defining
    /// tags and putting them on. Keyed by the kurin or by the person; who gets it is the kurin's policy.
    /// </summary>
    MemberTag,

    /// <summary>The kurin's settings page, read whole by its КВ. Keyed by the kurin; changing them stays <c>Kurin:Update</c>.</summary>
    KurinSettings,

    /// <summary>
    /// The kurin's archive: former offices, memberships and dissolved гуртки. Read and Update are
    /// seeing and correcting dates and roles; Delete is the danger zone and needs its ticket too.
    /// Keyed by the kurin; a group-scoped grant reaches the records of the гуртки one leads.
    /// </summary>
    KurinArchive
}

/// <summary>
/// The breadth at which a <see cref="PermissionModel"/> applies. This is the "where" axis of
/// authorization, orthogonal to the "what" (resource + action): a role may manage groups
/// across the whole kurin, only within the groups it leads, or only records it owns.
/// Wider tiers subsume narrower ones (<see cref="KurinWide"/> beats <see cref="OwnGroups"/>
/// beats <see cref="Own"/>).
/// </summary>
public enum Scope
{
    /// <summary>Only resources the current user personally owns (own member profile/progress).</summary>
    Own,

    /// <summary>Only resources inside the groups the user leads.</summary>
    OwnGroups,

    /// <summary>Any resource inside the user's kurin.</summary>
    KurinWide
}

/// <summary>What a duty is about; the dashboard knows where each kind is done.</summary>
public enum MyDutyKind
{
    /// <summary>Вмілості handed in and waiting to be confirmed.</summary>
    BadgesToReview,
    /// <summary>Transfers from гуртки the kurin's скарбник has not confirmed receiving.</summary>
    TransfersToConfirm,
    /// <summary>Entries in a box nobody has verified yet.</summary>
    EntriesToVerify,
    /// <summary>A past event worth points where nobody has been marked present.</summary>
    EventWithoutAttendance,
    /// <summary>A senior ступінь a person entered for themselves, waiting for the Звʼязковий; one duty per person.</summary>
    LevelsToConfirm
}

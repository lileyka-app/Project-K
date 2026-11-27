using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.Common.Models.IdentityModule;

/// <summary>
/// What an account may do, and where. Resolved fresh for the kurin the account is currently in:
/// a виховник of one kurin is a виховник there and an ordinary member everywhere else, which is a
/// sentence that cannot be said by roles stored on the account itself.
/// <para>
/// It is the one answer to "what roles does this person have". Nothing reads the identity store for
/// that any more — it holds <see cref="SystemRoleRules.Admin"/> and nothing else that matters here.
/// </para>
/// </summary>
public sealed record AccessContextModel(
    Guid UserKey,
    Guid? KurinKey,
    IReadOnlyCollection<string> Roles)
{
    public bool IsAdmin => Roles.Contains(SystemRoleRules.Admin, StringComparer.OrdinalIgnoreCase);

    /// <summary>An account with no kurin and nothing but the baseline. Used where there is no user.</summary>
    public static AccessContextModel None(Guid userKey) => new(userKey, null, [SystemRoleRules.Member]);
}

/// <summary>
/// One row of the kurin's policy: the permission a capability grants, what each audience gets
/// when the kurin has not said otherwise, and whether the Youth column may be changed at all.
/// </summary>
/// <param name="Key">The capability.</param>
/// <param name="Group">The settings section it is shown in.</param>
/// <param name="Resource">The resource of the permission it grants.</param>
/// <param name="Action">The action of the permission it grants. Leveled capabilities share it.</param>
/// <param name="Defaults">The reach of every audience by default; every audience is present.</param>
/// <param name="YouthConfigurable">
/// Whether a kurin may change what youths get. Only data rows: an action is never handed to the
/// baseline every account carries.
/// </param>
/// <param name="Reaches">
/// The reaches a cell of this row may hold, narrowest first. A right with no гурток to bound it —
/// aiming at the whole kurin — offers only nobody or the kurin.
/// </param>
public sealed record CapabilityDescriptorModel(
    KurinCapability Key,
    CapabilityGroup Group,
    ResourceType Resource,
    ResourceAction Action,
    IReadOnlyDictionary<PolicyAudience, CapabilityScope> Defaults,
    bool YouthConfigurable,
    IReadOnlyList<CapabilityScope> Reaches)
{
    /// <summary>Whether a cell of this row may hold <paramref name="reach"/>.</summary>
    public bool Offers(CapabilityScope reach) => Reaches.Contains(reach);

    /// <summary>Whether the audience's cell is fixed and no kurin may change it.</summary>
    public bool IsLocked(PolicyAudience audience) =>
        audience == PolicyAudience.Zvyazkovyi
        || (audience == PolicyAudience.Youth && !YouthConfigurable);
}

/// <summary>Lightweight reference to a провід/КВ: its key, провід type and (for a гуртковий провід) its group.</summary>
public sealed record LeadershipRefModel(Guid LeadershipKey, LeadershipType Type, Guid? GroupKey);

/// <summary>
/// What an account holds over гуртки in one kurin, each source as stored: the гуртки of the гуртковий
/// offices it sits in there, those of its mentor assignments in force (not narrowed to the kurin), and
/// the гурток it is a member of. Which of them make the "own groups" tier is <c>LedGroupRules</c>' to say.
/// </summary>
public sealed record LedGroupSourcesRowModel(
    IReadOnlyList<Guid> OfficeGroupKeys,
    IReadOnlyList<Guid> MentorGroupKeys,
    Guid? OwnGroupKey);

/// <summary>An office a member currently holds: the провід it belongs to and the role within it.</summary>
public sealed record OfficeModel(LeadershipType Type, OfficeRole Role);

/// <summary>
/// A single granted capability: an <see cref="ResourceAction"/> on a <see cref="ResourceType"/>
/// at a given <see cref="Enums.IdentityModule.Scope"/>. Permissions are the one authorization vocabulary shared
/// by <c>ResourceAccessService</c>, the request policies and the frontend — roles map to a set of
/// these via <see cref="RolePermissionRules"/>, and nothing checks role names directly.
/// </summary>
public readonly record struct PermissionModel(ResourceType Resource, ResourceAction Action, Scope Scope)
{
    /// <summary>Stable string form (<c>Resource:Action:Scope</c>) for JWT claims and the frontend.</summary>
    public string ToClaimValue() => $"{Resource}:{Action}:{Scope}";
}

/// <summary>
/// How the account proved itself, and the stamp a grant made from it is bound to. A verified result
/// also names the account, for whoever is told about what it did: an administrator has no member card.
/// </summary>
public sealed record ReauthenticationModel(ReauthenticationOutcome Outcome, ReauthenticationMethod Method, string? SecurityStamp = null, string? AccountName = null)
{
    public bool Succeeded => Outcome == ReauthenticationOutcome.Verified;
}

public sealed record ResourceAccessDecisionModel(bool IsAllowed, string Reason)
{
    public static ResourceAccessDecisionModel Allow(string reason = "Access granted.") =>
        new(true, reason);

    public static ResourceAccessDecisionModel Deny(string reason) =>
        new(false, reason);
}

/// <summary>
/// The keys an authorization decision is made from. MemberUserKey is the user a member
/// record belongs to, used for the "own profile" rules.
/// <para>
/// <paramref name="GroupKeys"/> covers resources that reach more than one гурток at once — an agenda
/// item may be assigned to several. A group-scoped grant passes when <paramref name="GroupKey"/> or
/// any entry of <paramref name="GroupKeys"/> is led by the caller.
/// </para>
/// </summary>
public sealed record ResourceScopeModel(
    Guid KurinKey,
    Guid? GroupKey,
    Guid? MemberUserKey,
    IReadOnlyCollection<Guid>? GroupKeys = null);

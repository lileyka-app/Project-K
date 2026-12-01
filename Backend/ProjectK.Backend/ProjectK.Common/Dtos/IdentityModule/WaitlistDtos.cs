namespace ProjectK.Common.Dtos.IdentityModule;

/// <summary>One address that several members or accounts share.</summary>
public sealed record DuplicateEmailConflictDto(string Email, IReadOnlyList<Guid> MemberKeys, IReadOnlyList<Guid> UserKeys);

/// <summary>A member and its account that disagree on the kurin. Nothing produces it any more; the list stays in the report.</summary>
public sealed record InconsistentLinkDto(Guid MemberKey, Guid UserKey, Guid MemberKurinKey, Guid? UserKurinKey);

/// <summary>
/// The kurin an admin opened and the account its Зв'язковий will claim. <see cref="InvitationSent"/>
/// is false when both were stored but the letter did not go; it can be sent again by address
/// (<c>invitation/resend</c>, or «Забув пароль»).
/// </summary>
public sealed record KurinFounderAccountInvitationDto(Guid KurinKey, Guid UserKey, string Email, bool InvitationSent);

/// <summary>What the admin checks before a data migration: accounts and members that do not line up.</summary>
public sealed record MigrationPreflightReportDto(
    IReadOnlyList<DuplicateEmailConflictDto> DuplicateEmailConflicts,
    IReadOnlyList<OrphanMemberDto> OrphanMembers,
    IReadOnlyList<OrphanUserDto> OrphanUsers,
    IReadOnlyList<InconsistentLinkDto> InconsistentLinks,
    int TotalMembers,
    int TotalUsers);

/// <summary>A member that points at an account which does not exist.</summary>
public sealed record OrphanMemberDto(Guid MemberKey, string Name, string Email, Guid? MissingUserKey);

/// <summary>An account no member is linked to.</summary>
public sealed record OrphanUserDto(Guid UserKey, string UserName, string Email);

/// <summary>Whether the instance has its first administrator yet.</summary>
public sealed record SetupStatusDto(bool IsInitialized);

/// <summary>
/// The invitation an approved application got. <see cref="InvitationSent"/> is false when the
/// approval and the account were stored but the letter did not go; it is sent again from the entry.
/// </summary>
public sealed record WaitlistApprovalDto(Guid InvitationKey, bool InvitationSent);

/// <summary>Body of <c>POST api/auth/onboarding/waitlist/{key}/approve</c>.</summary>
public sealed class ApproveWaitlistEntryRequest
{
    public string? KraiCode { get; set; }
}

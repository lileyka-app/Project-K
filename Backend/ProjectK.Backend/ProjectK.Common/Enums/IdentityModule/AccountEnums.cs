namespace ProjectK.Common.Enums.IdentityModule;

/// <summary>What a caller must know about an address before it offers an account for it.</summary>
public enum AccountAvailability
{
    /// <summary>No account and no pending waitlist entry hold this address.</summary>
    Available,

    /// <summary>An account already exists for this address.</summary>
    EmailTaken,

    /// <summary>A waitlist entry is already queued for this address; approving it is the way in.</summary>
    WaitlistPending
}

// System-level roles only. Kurin authority is no longer modelled here — it comes from
// діловодські offices (see ProjectK.Common.Rules.IdentityModule.SystemRoleNames / RolePermissionRules).
public enum UserRole
{
    Admin,
    Member
}

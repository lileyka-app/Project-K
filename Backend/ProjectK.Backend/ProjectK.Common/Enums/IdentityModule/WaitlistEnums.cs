namespace ProjectK.Common.Enums.IdentityModule;

public enum OnboardingStatus
{
    RegisteredInactive = 0,
    PendingActivation = 1,
    Active = 2,
    Suspended = 3,
    Archived = 4
}

public enum WaitlistEntrySource
{
    /// <summary>Submitted through the public waitlist form.</summary>
    Application = 0,

    /// <summary>Opened on someone's behalf when a провід gave a member an account directly.</summary>
    DirectAdd = 1
}

public enum WaitlistVerificationStatus
{
    Submitted = 0,
    NeedsManualVerification = 1,
    Verified = 2,
    Rejected = 3,
    ApprovedForInvitation = 4
}

namespace ProjectK.Common.Enums.NotificationsModule;

public enum AppNotificationSeverity
{
    Info = 0,
    Success = 1,
    Warn = 2,
    Error = 3
}

public enum AppNotificationType
{
    MemberProfileVerified = 0,
    MemberProfileChangedAfterVerification = 1,
    MemberSkillSubmittedForReview = 2,
    MemberAwardSubmitted = 3,
    MemberAwardReviewed = 4,
    MemberWarningAssigned = 5,
    LeadershipChanged = 6,
    MemberSkillReviewed = 7,
    AgendaItemAssigned = 8,
    AgendaItemUpdated = 9,
    AgendaItemStatusChanged = 10,
    AgendaItemDeleted = 11,
    WaitlistEntrySubmitted = 12,
    CalendarFeedRevoked = 13,
    KurinBranchRequestSubmitted = 14,
    KurinBranchRequestReviewed = 15,
    MembershipRequested = 16,
    MembershipRequestDecided = 17,
    ArchiveDangerZoneEntered = 18
}

/// <summary>What waits on a reviewer, which decides who is told about it.</summary>
public enum ReviewSubject
{
    /// <summary>A profile that needs checking again: whoever may update the member.</summary>
    Profile,

    /// <summary>A відзначення to confirm: whoever the kurin's policy lets confirm one.</summary>
    Award,

    /// <summary>A вмілість to review: whoever the kurin's policy lets review one.</summary>
    Badge
}

/// <summary>What became of one push.</summary>
public enum WebPushOutcome
{
    Delivered,

    /// <summary>The push service no longer knows the device (404/410): its row should go.</summary>
    Gone,

    /// <summary>Anything else — refused, throttled, unreachable. Logged; the row stays.</summary>
    Failed
}

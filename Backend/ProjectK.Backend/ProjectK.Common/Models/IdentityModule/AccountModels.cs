using ProjectK.Common.Enums.IdentityModule;

namespace ProjectK.Common.Models.IdentityModule;

/// <summary>The account that was created and the invitation that lets its owner claim it.</summary>
public sealed record AccountProvisioningModel(Guid UserKey, Guid InvitationKey, string InvitationToken);

/// <summary>
/// The account to issue. <paramref name="WaitlistEntryKey"/> is the entry the invitation hangs off:
/// an approved registration names the entry it came from, while a member being given an account has
/// none — passing null opens one, already approved, on their behalf. No kurin: where the person
/// belongs is said by their membership, never by the account.
/// </summary>
public sealed record AccountProvisioningRequestModel(
    string Email,
    string FirstName,
    string LastName,
    Guid? WaitlistEntryKey,
    string? PhoneNumber = null,
    DateOnly? DateOfBirth = null);

/// <summary>
/// The account behind a member, as far as the member's own screens need it: the address it signs in
/// with and whether anyone has claimed it yet.
/// </summary>
public sealed record AccountSnapshotModel(Guid UserKey, string Email, OnboardingStatus Status);

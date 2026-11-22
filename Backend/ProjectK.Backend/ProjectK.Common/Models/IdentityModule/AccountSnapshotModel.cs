using ProjectK.Common.Enums.IdentityModule;

namespace ProjectK.Common.Models.IdentityModule;

/// <summary>
/// The account behind a member, as far as the member's own screens need it: the address it signs in
/// with and whether anyone has claimed it yet.
/// </summary>
public sealed record AccountSnapshotModel(Guid UserKey, string Email, OnboardingStatus Status);

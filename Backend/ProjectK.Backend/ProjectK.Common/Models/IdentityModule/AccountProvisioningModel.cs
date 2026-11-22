namespace ProjectK.Common.Models.IdentityModule;

/// <summary>The account that was created and the invitation that lets its owner claim it.</summary>
public sealed record AccountProvisioningModel(Guid UserKey, Guid InvitationKey, string InvitationToken);

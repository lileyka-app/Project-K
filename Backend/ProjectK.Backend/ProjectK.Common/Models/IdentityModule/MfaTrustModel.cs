namespace ProjectK.Common.Models.IdentityModule;

/// <summary>A trust token read back: whose it is, and the stamp the account had when it was issued.</summary>
public sealed record MfaTrustModel(Guid UserId, string SecurityStamp);

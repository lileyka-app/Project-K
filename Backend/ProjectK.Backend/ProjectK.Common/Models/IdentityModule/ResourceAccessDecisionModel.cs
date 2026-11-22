namespace ProjectK.Common.Models.IdentityModule;

public sealed record ResourceAccessDecisionModel(bool IsAllowed, string Reason)
{
    public static ResourceAccessDecisionModel Allow(string reason = "Access granted.") =>
        new(true, reason);

    public static ResourceAccessDecisionModel Deny(string reason) =>
        new(false, reason);
}

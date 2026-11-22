namespace ProjectK.Common.Models.MemberModule;

/// <summary>
/// Whether a member exists and which account it is linked to. The account flow needs both before it
/// writes anything, and neither is worth loading the member's whole graph for.
/// </summary>
public sealed record MemberAccountLinkModel(Guid MemberKey, Guid? UserKey);

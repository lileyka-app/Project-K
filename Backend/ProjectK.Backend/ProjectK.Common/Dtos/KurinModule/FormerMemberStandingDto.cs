namespace ProjectK.Common.Dtos.KurinModule;

/// <summary>
/// A former member and the kurins they stand in now, named only by number. Empty when they stand
/// nowhere: then the kurin takes them back without asking anyone.
/// </summary>
public sealed record FormerMemberStandingDto(FormerMemberDto Former, IReadOnlyList<MembershipTransferKurinDto> StandsIn, MembershipTransferOptionsDto Offer);

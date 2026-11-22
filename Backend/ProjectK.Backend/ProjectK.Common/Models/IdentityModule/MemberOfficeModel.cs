using ProjectK.Common.Enums.KurinModule;

namespace ProjectK.Common.Models.IdentityModule;

/// <summary>An office a member currently holds: the провід it belongs to and the role within it.</summary>
public sealed record MemberOfficeModel(LeadershipType Type, LeadershipRole Role);

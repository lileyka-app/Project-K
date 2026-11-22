using ProjectK.Common.Enums.Shared;

namespace ProjectK.Common.Models.KurinModule;

public sealed record KurinReportGroupMemberModel(
    Guid MemberKey,
    string FullName,
    string Email,
    string? PhoneNumber,
    PlastLevel? LatestPlastLevel);

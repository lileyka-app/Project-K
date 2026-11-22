using ProjectK.Common.Enums.KurinModule;

namespace ProjectK.Common.Models.KurinModule;

public sealed record KurinReportLeadershipHistoryModel(
    LeadershipType Type,
    string TypeLabel,
    LeadershipRole Role,
    string RoleLabel,
    string? ScopeName,
    DateOnly StartDate,
    DateOnly? EndDate);

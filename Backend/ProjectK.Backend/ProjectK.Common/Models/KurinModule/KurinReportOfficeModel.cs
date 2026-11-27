using ProjectK.Common.Enums.KurinModule;

namespace ProjectK.Common.Models.KurinModule;

public sealed record KurinReportOfficeModel(
    LeadershipType Type,
    string TypeLabel,
    OfficeRole Role,
    string RoleLabel,
    string? ScopeName,
    DateOnly StartDate,
    DateOnly? EndDate);

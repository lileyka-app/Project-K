using ProjectK.Common.Enums.ProbesAndBadgesModule;

namespace ProjectK.Common.Models.KurinModule;

public sealed record KurinReportBadgeModel(
    string BadgeId,
    string BadgeTitle,
    BadgeProgressStatus Status,
    string StatusLabel,
    DateTime? ReviewedAtUtc,
    string? ReviewedByName,
    string? ReviewedByRole);

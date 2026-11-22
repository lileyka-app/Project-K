using ProjectK.Common.Enums.ProbesAndBadgesModule;

namespace ProjectK.Common.Models.ProbesAndBadgesModule;

/// <summary>One confirmed вмілість, with who confirmed it and in what capacity.</summary>
public sealed record BadgeConfirmedDetailModel(
    string BadgeId,
    BadgeProgressStatus Status,
    DateTime? ReviewedAtUtc,
    string? ReviewedByName,
    string? ReviewedByRole);

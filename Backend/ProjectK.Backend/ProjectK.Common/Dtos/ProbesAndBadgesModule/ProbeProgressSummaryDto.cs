using ProjectK.Common.Enums.ProbesAndBadgesModule;

namespace ProjectK.Common.Dtos.ProbesAndBadgesModule;

/// <summary>One probe, as far as a person has taken it.</summary>
public sealed record ProbeProgressSummaryDto(
    string ProbeId,
    ProbeProgressStatus Status,
    Guid KurinKey,
    DateTime? CompletedAtUtc,
    DateTime? VerifiedAtUtc);

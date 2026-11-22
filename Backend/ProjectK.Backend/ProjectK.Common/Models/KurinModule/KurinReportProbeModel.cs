using ProjectK.Common.Enums.ProbesAndBadgesModule;

namespace ProjectK.Common.Models.KurinModule;

public sealed record KurinReportProbeModel(
    string ProbeId,
    string ProbeTitle,
    ProbeProgressStatus Status,
    string StatusLabel,
    DateTime? CompletedAtUtc,
    string? CompletedByName,
    DateTime? VerifiedAtUtc,
    string? VerifiedByName);

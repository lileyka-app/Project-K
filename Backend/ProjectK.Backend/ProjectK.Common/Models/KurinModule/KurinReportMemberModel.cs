using ProjectK.Common.Enums.Shared;

namespace ProjectK.Common.Models.KurinModule;

public sealed record KurinReportMemberModel(
    Guid MemberKey,
    Guid? UserKey,
    Guid? GroupKey,
    string? GroupName,
    string FullName,
    string Initials,
    string Email,
    string PhoneNumber,
    DateOnly DateOfBirth,
    string? Address,
    string? School,
    string? ProfilePhotoUrl,
    byte[]? ProfilePhotoBytes,
    PlastLevel? LatestPlastLevel,
    /// <summary>The гуртки this person runs as виховник. Empty for a юнак.</summary>
    IReadOnlyList<string> MentoredGroupNames,
    IReadOnlyList<KurinReportPlastLevelModel> PlastLevels,
    IReadOnlyList<KurinReportProbeModel> Probes,
    IReadOnlyList<KurinReportBadgeModel> ConfirmedBadges,
    IReadOnlyList<KurinReportWarningModel> ActiveWarnings,
    IReadOnlyList<KurinReportAwardModel> Awards,
    IReadOnlyList<KurinReportLeadershipHistoryModel> LeadershipHistory,
    /// <summary>The kurin's tags on this person, by name. Empty when the kurin has tags off.</summary>
    IReadOnlyList<string> Tags);

using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Enums.ProbesAndBadgesModule;

namespace ProjectK.Common.Models.KurinModule;

public sealed record KurinReportAwardModel(
    MemberAwardLevel? Level,
    string LevelLabel,
    DateTime DateAcquired,
    string? Note,
    BadgeProgressStatus Status,
    string StatusLabel);

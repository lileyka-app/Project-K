using ProjectK.Common.Enums.MemberModule;

namespace ProjectK.Common.Models.KurinModule;

public sealed record KurinReportWarningModel(
    MemberWarningLevel Level,
    string LevelLabel,
    DateTime IssuedAtUtc,
    DateTime ExpiresAtUtc,
    bool IsRevoked);

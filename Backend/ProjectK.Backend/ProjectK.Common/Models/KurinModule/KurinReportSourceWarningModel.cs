using ProjectK.Common.Enums.MemberModule;

namespace ProjectK.Common.Models.KurinModule;

/// <summary>A пересторога as the report reads it, revoked and expired ones included.</summary>
public sealed record KurinReportSourceWarningModel(
    MemberWarningLevel Level,
    DateTime IssuedAtUtc,
    DateTime ExpiresAtUtc,
    DateTime? RevokedAtUtc);

using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Enums.ProbesAndBadgesModule;

namespace ProjectK.Common.Models.KurinModule;

/// <summary>A відзначення as the report reads it, in whatever state it stands.</summary>
public sealed record KurinReportSourceAwardModel(
    MemberAwardLevel? Level,
    string? CatalogId,
    DateTime DateAcquired,
    string? Note,
    BadgeProgressStatus Status);

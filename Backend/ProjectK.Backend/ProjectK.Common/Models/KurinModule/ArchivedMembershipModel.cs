using ProjectK.Common.Enums.KurinModule;

namespace ProjectK.Common.Models.KurinModule;

/// <summary>A membership that has ended, with the гуртки it passed through.</summary>
public sealed record ArchivedMembershipModel(
    Guid MembershipKey,
    Guid MemberKey,
    Guid? UserKey,
    MembershipKind Kind,
    DateTime JoinedAtUtc,
    DateTime LeftAtUtc,
    IReadOnlyList<ArchivedGroupPeriodModel> GroupPeriods);

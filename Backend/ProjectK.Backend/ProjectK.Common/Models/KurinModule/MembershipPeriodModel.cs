using ProjectK.Common.Enums.KurinModule;

namespace ProjectK.Common.Models.KurinModule;

/// <summary>
/// One membership as the archive corrects or deletes it: whose it is, its гурток now, its kind and
/// when it ran. A null end is a membership still running.
/// </summary>
public sealed record MembershipPeriodModel(
    Guid MembershipKey,
    Guid MemberKey,
    Guid? GroupKey,
    MembershipKind Kind,
    DateTime JoinedAtUtc,
    DateTime? LeftAtUtc);

using ProjectK.Common.Enums.KurinModule;

namespace ProjectK.Common.Models.KurinModule;

/// <summary>
/// The archive's danger-zone ticket read back: whose it is, the kurin it was issued for, its own
/// id (what the server keeps live and ends early) and the account's stamp at issue.
/// </summary>
public sealed record ArchiveDangerTicketModel(Guid UserId, Guid KurinKey, Guid TicketId, string SecurityStamp);

/// <summary>A stretch in one гурток. A null start is one already running when the record began.</summary>
public sealed record ArchivedGroupPeriodModel(Guid GroupKey, string? GroupName, DateTime? FromUtc, DateTime? ToUtc);

/// <summary>A membership that has ended, with the гуртки it passed through.</summary>
public sealed record ArchivedMembershipModel(
    Guid MembershipKey,
    Guid MemberKey,
    Guid? UserKey,
    MembershipKind Kind,
    DateTime JoinedAtUtc,
    DateTime LeftAtUtc,
    IReadOnlyList<ArchivedGroupPeriodModel> GroupPeriods);

/// <summary>
/// One holding of an office in the kurin, current or past, with the гурток it was in. A dissolved
/// гурток still names its holdings: that is what the archive keeps it for.
/// </summary>
public sealed record ArchivedOfficeModel(
    Guid HistoryKey,
    Guid LeadershipKey,
    LeadershipType Type,
    OfficeRole Role,
    Guid MemberKey,
    DateOnly StartDate,
    DateOnly? EndDate,
    Guid? GroupKey,
    string? GroupName,
    bool GroupDissolved);

public sealed record DissolvedGroupModel(Guid GroupKey, string Name, DateTime DissolvedAtUtc);

/// <summary>A kurin's rules for its done tasks, in days; an empty period switches that step off.</summary>
public sealed record KurinTaskArchivePolicyModel(int? AutoArchiveAfterDays, int? PurgeAfterDays);

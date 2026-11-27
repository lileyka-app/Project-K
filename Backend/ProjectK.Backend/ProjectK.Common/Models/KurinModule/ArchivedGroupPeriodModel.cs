namespace ProjectK.Common.Models.KurinModule;

/// <summary>A stretch in one гурток. A null start is one already running when the record began.</summary>
public sealed record ArchivedGroupPeriodModel(Guid GroupKey, string? GroupName, DateTime? FromUtc, DateTime? ToUtc);

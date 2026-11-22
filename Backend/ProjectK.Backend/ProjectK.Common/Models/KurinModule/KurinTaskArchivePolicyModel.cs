namespace ProjectK.Common.Models.KurinModule;

/// <summary>A kurin's rules for its done tasks, in days; an empty period switches that step off.</summary>
public sealed record KurinTaskArchivePolicyModel(int? AutoArchiveAfterDays, int? PurgeAfterDays);

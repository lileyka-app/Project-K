namespace ProjectK.Common.Models.KurinModule;

/// <summary>One of the kurin's tags, by name.</summary>
public sealed record KurinTagSummaryModel(Guid KurinTagKey, string Name, string ColorHex);

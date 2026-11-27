namespace ProjectK.Common.Models.KurinModule;

/// <summary>A kurin's tag switches with the defaults filled in.</summary>
public sealed record KurinTagSettingsStateModel(bool Enabled, bool EnabledByDefault, bool OwnTagsVisible);

/// <summary>One of the kurin's tags, by name.</summary>
public sealed record KurinTagSummaryModel(Guid KurinTagKey, string Name, string ColorHex);

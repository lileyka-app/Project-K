namespace ProjectK.Common.Models.KurinModule;

/// <summary>A kurin's tag switches with the defaults filled in.</summary>
public sealed record KurinTagSettingsStateModel(bool Enabled, bool EnabledByDefault, bool OwnTagsVisible);

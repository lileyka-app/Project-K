namespace ProjectK.Common.Dtos.KraiModule;

public sealed record KraiCatalogSettingsDto(
    IReadOnlyList<string> BadgeSources,
    IReadOnlyList<string> HiddenBadges);

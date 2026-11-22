namespace ProjectK.Common.Dtos.KraiModule;

/// <summary>A край's profile with every value filled in: what the rest of Lilejka reads.</summary>
public sealed record KraiProfileDto(
    string KraiCode,
    string KraiName,
    int Revision,
    KraiCatalogSettingsDto Catalog,
    KraiLocaleSettingsDto Locale,
    KraiCardFieldsSettingsDto CardFields,
    KraiDuesSettingsDto Dues);

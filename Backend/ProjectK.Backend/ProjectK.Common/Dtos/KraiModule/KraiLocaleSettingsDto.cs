namespace ProjectK.Common.Dtos.KraiModule;

public sealed record KraiLocaleSettingsDto(
    string Currency,
    string TimeZone,
    string NumberLocale);

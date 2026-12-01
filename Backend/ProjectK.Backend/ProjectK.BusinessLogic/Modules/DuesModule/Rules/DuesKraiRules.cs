using ProjectK.BusinessLogic.Modules.DuesModule.Models;
using ProjectK.Common.Dtos.KraiModule;
using ProjectK.Common.Rules.AgendaModule;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Rules;

internal static class DuesKraiRules
{
    /// <summary>The край as dues read it: currency, number format, zone and its dues; the default for a kurin with no profile.</summary>
    public static DuesKraiModel ToDuesKrai(this KraiProfileDto? profile) => profile is null
        ? DuesKraiModel.Default
        : new(profile.Locale.Currency, profile.Locale.NumberLocale, AgendaRecurrenceRules.ResolveZone(profile.Locale.TimeZone), profile.Dues);
}

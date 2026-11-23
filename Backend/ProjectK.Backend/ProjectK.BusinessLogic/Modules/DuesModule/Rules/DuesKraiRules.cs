using ProjectK.BusinessLogic.Modules.DuesModule.Models;
using ProjectK.Common.Dtos.KraiModule;
using ProjectK.Common.Rules.AgendaModule;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Rules;

internal static class DuesKraiRules
{
    public static DuesKraiModel ToDuesKrai(this KraiProfileDto profile) =>
        new(profile.Locale.Currency, profile.Locale.NumberLocale, AgendaRecurrenceRules.ResolveZone(profile.Locale.TimeZone), profile.Dues);
}

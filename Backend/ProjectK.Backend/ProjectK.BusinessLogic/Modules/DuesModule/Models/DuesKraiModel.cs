using ProjectK.Common.Dtos.KraiModule;
using ProjectK.Common.Enums.DuesModule;
using ProjectK.Common.Models.DuesModule;
using ProjectK.Common.Rules.AgendaModule;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Models;

/// <summary>
/// What a kurin's вкладка takes from its край: the currency it is counted in, how its numbers are
/// written, the clock its quarters turn on, and where it is handed up. A quarter turns at midnight
/// in the край's zone, not in UTC, so a kurin in Kyiv is not charged two hours late, nor one in
/// Toronto five hours early.
/// </summary>
internal sealed record DuesKraiModel(string Currency, string NumberLocale, TimeZoneInfo Zone, KraiDuesSettingsDto Dues)
{
    /// <summary>How Lilejka counted before краї had profiles.</summary>
    public static DuesKraiModel Default { get; } = new("UAH", "uk-UA", AgendaRecurrenceRules.DefaultZone, KraiDuesSettingsDto.Default);

    /// <summary>The day it is in the край when the clock reads <paramref name="now"/>.</summary>
    public DateOnly Today(DateTimeOffset now) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, Zone).DateTime);

    /// <summary>The quarter it is in the край when the clock reads <paramref name="now"/>.</summary>
    public DuesQuarterModel QuarterOf(DateTimeOffset now) => DuesQuarterModel.Of(Today(now));

    /// <summary>The quarter a moment stored in UTC falls into in the край.</summary>
    public DuesQuarterModel QuarterOf(DateTime utc) => QuarterOf(new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc)));

    /// <summary>Whether a new стаття may send its money there. What is already set stays as it is.</summary>
    public bool Takes(DuesRecipient recipient) => recipient switch
    {
        DuesRecipient.Stanytsia => Dues.PaysStanytsia,
        DuesRecipient.Krai => Dues.PaysKrai,
        _ => true
    };

    /// <summary>Whether the kurin's box may hand money on that way.</summary>
    public bool Takes(DuesEntryKind kind) => kind switch
    {
        DuesEntryKind.TransferToStanytsia => Dues.PaysStanytsia,
        DuesEntryKind.TransferToKrai => Dues.PaysKrai,
        _ => true
    };
}

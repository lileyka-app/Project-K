using System.Globalization;
using ProjectK.BusinessLogic.Modules.KurinModule.Features.Import;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Rules.KurinModule;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Rules;

/// <summary>
/// What the roster import asks of a kurin, by its branch. One place for it, so the check of a row,
/// the fields the mapping screen offers and the template file cannot disagree. A УПЮ kurin places
/// every person in a гурток; a УСП or УПС kurin has none and takes people into the kurin itself —
/// everything else is the same.
/// <para>
/// A guess at what a column is, from the words in its heading. Only a guess — the провід confirms
/// or changes every one of them on the mapping screen, which is what lets the import read a table
/// nobody wrote for us.
/// </para>
/// <para>
/// Turning what people write in a roster into what the system stores. Every method here answers
/// "or null" rather than throwing: a value it cannot read is a rejected row with a reason, not a
/// failed import.
/// </para>
/// </summary>
internal static class RosterImportRules
{
    private static readonly RosterField[] YouthRequired =
    [
        RosterField.LastName,
        RosterField.FirstName,
        RosterField.DateOfBirth,
        RosterField.PlastLevel,
        RosterField.PlastLevelDate,
        RosterField.GroupName,
        RosterField.Email
    ];

    private static readonly RosterField[] SeniorRequired =
        [.. YouthRequired.Where(field => field != RosterField.GroupName)];

    /// <summary>
    /// Asked but not required. The kurin column only warns: the import always lands in the kurin
    /// it was started from.
    /// </summary>
    private static readonly RosterField[] Optional =
    [
        RosterField.MiddleName,
        RosterField.KurinNumber,
        RosterField.PhoneNumber
    ];

    /// <summary>The template's headings — each one is what <see cref="RosterImportRules"/> reads back as its field.</summary>
    private static readonly IReadOnlyDictionary<RosterField, string> Headings = new Dictionary<RosterField, string>
    {
        [RosterField.LastName] = "Прізвище",
        [RosterField.FirstName] = "Ім'я",
        [RosterField.MiddleName] = "По батькові",
        [RosterField.DateOfBirth] = "Дата народження",
        [RosterField.PlastLevel] = "Пластовий ступінь",
        [RosterField.PlastLevelDate] = "Дата ступеня",
        [RosterField.GroupName] = "Гурток",
        [RosterField.Email] = "Пошта",
        [RosterField.PhoneNumber] = "Телефон"
    };

    /// <summary>Whether each row names a гурток to be placed in.</summary>
    public static bool PlacesInGroups(Ulad branch) => !KurinUladRules.IsSenior(branch);

    /// <summary>The fields a row cannot go without, in the order the screen names them.</summary>
    public static IReadOnlyList<RosterField> RequiredFor(Ulad branch)
        => PlacesInGroups(branch) ? YouthRequired : SeniorRequired;

    public static IReadOnlyList<RosterField> OptionalFor(Ulad branch) => Optional;

    /// <summary>
    /// The ступені a «Дата: …» column can be. Cumulative, as the registry's columns are: a senior kurin
    /// still keeps the day its people were заприсяжені. A senior kurin gets the whole ladder: it is often
    /// УСП and УПС at once, and its main branch alone would leave the сеніорські dates out.
    /// </summary>
    public static IReadOnlyList<PlastLevel> LevelDatesFor(Ulad branch)
        => PlacesInGroups(branch) ? PlastLevelRules.DefaultFor(branch) : PlastLevelRules.InOrder;

    /// <summary>What the mapping screen offers this kurin.</summary>
    public static RosterImportFieldsDto FieldsFor(Ulad branch)
        => new(RequiredFor(branch), OptionalFor(branch), LevelDatesFor(branch), PlacesInGroups(branch));

    /// <summary>
    /// A field the kurin has no use for is not suggested: a «Гурток» column in a senior kurin's
    /// file starts on «Не імпортувати» rather than on a field the screen does not offer.
    /// </summary>
    public static RosterField Offered(RosterField field, Ulad branch)
        => field == RosterField.GroupName && !PlacesInGroups(branch) ? RosterField.Ignore : field;

    /// <summary>
    /// The template's header row: the required fields and the phone, in the order a person fills
    /// them in. The kurin column is left out — the file is for this kurin.
    /// </summary>
    public static IReadOnlyList<(RosterField Field, string Heading)> TemplateColumnsFor(Ulad branch)
    {
        var required = RequiredFor(branch);
        IEnumerable<RosterField> order =
        [
            RosterField.LastName,
            RosterField.FirstName,
            RosterField.MiddleName,
            RosterField.DateOfBirth,
            RosterField.PlastLevel,
            RosterField.PlastLevelDate,
            RosterField.GroupName,
            RosterField.Email,
            RosterField.PhoneNumber
        ];

        return order
            .Where(field => required.Contains(field) || Optional.Contains(field))
            .Select(field => (field, Headings[field]))
            .ToList();
    }

    /// <summary>
    /// Ordered: the first needle found wins, so «дата народження» is matched before the bare
    /// «дата», and «дата вступу» before «вступ».
    /// </summary>
    private static readonly (string Needle, RosterField Field, PlastLevel? Level)[] Needles =
    [
        ("по батьк", RosterField.MiddleName, null),
        ("прізвищ", RosterField.LastName, null),
        ("призвищ", RosterField.LastName, null),
        ("народж", RosterField.DateOfBirth, null),
        ("др", RosterField.DateOfBirth, null),

        ("гетьман", RosterField.LevelDate, PlastLevel.HetmanskiySkob),
        ("старшопласт", RosterField.LevelDate, PlastLevel.Starshoplastun),
        ("перехід в усп", RosterField.LevelDate, PlastLevel.Starshoplastun),
        ("перехід в упс", RosterField.LevelDate, PlastLevel.Senior),
        ("сен. кер", RosterField.LevelDate, PlastLevel.SeniorKerivnytstva),
        ("сен. дов", RosterField.LevelDate, PlastLevel.SeniorDovirja),
        ("сен. пр", RosterField.LevelDate, PlastLevel.SeniorPratsi),
        ("заприсяж", RosterField.LevelDate, PlastLevel.Uchasnyk),
        ("прихильник", RosterField.LevelDate, PlastLevel.Prykhylnyk),
        ("розвідувач", RosterField.LevelDate, PlastLevel.Rozviduvach),
        ("скоб", RosterField.LevelDate, PlastLevel.Skob),
        ("вступ", RosterField.LevelDate, PlastLevel.Entry),

        ("дата ступ", RosterField.PlastLevelDate, null),
        ("ступ", RosterField.PlastLevel, null),
        ("курін", RosterField.KurinNumber, null),
        ("курен", RosterField.KurinNumber, null),
        ("гурт", RosterField.GroupName, null),
        ("телефон", RosterField.PhoneNumber, null),
        ("моб", RosterField.PhoneNumber, null),
        ("пошт", RosterField.Email, null),
        ("email", RosterField.Email, null),
        ("mail", RosterField.Email, null),
        ("адрес", RosterField.Address, null),
        ("школ", RosterField.School, null),
        ("навчанн", RosterField.School, null),
        ("ім", RosterField.FirstName, null),
        ("им", RosterField.FirstName, null),
        ("пiб", RosterField.LastName, null),
        ("піб", RosterField.LastName, null)
    ];

    public static (RosterField Field, PlastLevel? Level) Guess(string? header)
    {
        var text = header?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(text))
        {
            return (RosterField.Ignore, null);
        }

        foreach (var (needle, field, level) in Needles)
        {
            if (text.Contains(needle, StringComparison.Ordinal))
            {
                return (field, level);
            }
        }

        return (RosterField.Ignore, null);
    }

    private static readonly string[] DateFormats =
    [
        "yyyy-MM-dd",   // what the reader emits for a real Excel date
        "dd.MM.yyyy",
        "d.M.yyyy",
        "dd/MM/yyyy",
        "d/M/yyyy",
        "dd-MM-yyyy",
        "yyyy.MM.dd",
        "dd.MM.yy",
        "d.M.yy"
    ];

    /// <summary>
    /// Ступінь by the words rosters actually use. Matching is loose on purpose — «пл. розв.»,
    /// «Розвідувач» and «розвідувачка» are the same answer, and a роster written by hand will
    /// have all three.
    /// </summary>
    private static readonly (string Needle, PlastLevel Level)[] LevelNeedles =
    [
        ("сен. кер", PlastLevel.SeniorKerivnytstva),
        ("сеніор кер", PlastLevel.SeniorKerivnytstva),
        ("керівництв", PlastLevel.SeniorKerivnytstva),
        ("сен. дов", PlastLevel.SeniorDovirja),
        ("сеніор дов", PlastLevel.SeniorDovirja),
        ("довір", PlastLevel.SeniorDovirja),
        ("сен. пр", PlastLevel.SeniorPratsi),
        ("сеніор пр", PlastLevel.SeniorPratsi),
        ("прац", PlastLevel.SeniorPratsi),
        // "гетьм." is how the app itself prints it, and a roster pasted out of our own screens is
        // the likeliest file of all — so the short forms have to parse before the long ones.
        ("гетьм", PlastLevel.HetmanskiySkob),
        ("старш", PlastLevel.Starshoplastun),
        ("ст. пл", PlastLevel.Starshoplastun),
        ("усп", PlastLevel.Starshoplastun),
        ("сеніор", PlastLevel.Senior),
        ("сен.", PlastLevel.Senior),
        ("упс", PlastLevel.Senior),
        ("скоб", PlastLevel.Skob),
        ("вірлиц", PlastLevel.Skob),
        ("розв", PlastLevel.Rozviduvach),
        ("учасн", PlastLevel.Uchasnyk),
        ("уч.", PlastLevel.Uchasnyk),
        ("прихил", PlastLevel.Prykhylnyk),
        ("прих", PlastLevel.Prykhylnyk),
        ("вступ", PlastLevel.Entry)
    ];

    public static DateOnly? Date(string? raw)
    {
        var text = TextRules.TrimOrNull(raw);
        if (text is null)
        {
            return null;
        }

        foreach (var format in DateFormats)
        {
            if (DateOnly.TryParseExact(text, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            {
                return parsed;
            }
        }

        // Excel hands a bare number when the cell was never formatted as a date. 1899-12-30 is
        // its day zero, and the 1900 leap-year bug is already baked into that offset.
        if (double.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out var serial)
            && serial > 0
            && serial < 2958466)
        {
            return DateOnly.FromDateTime(new DateTime(1899, 12, 30, 0, 0, 0, DateTimeKind.Utc).AddDays(serial));
        }

        return null;
    }

    /// <summary>The ступінь a roster's word names, or null when nothing here recognises it.</summary>
    public static PlastLevel? Level(string? raw)
    {
        var text = TextRules.TrimOrNull(raw)?.ToLowerInvariant();
        if (text is null)
        {
            return null;
        }

        foreach (var (needle, level) in LevelNeedles)
        {
            if (text.Contains(needle, StringComparison.Ordinal))
            {
                return level;
            }
        }

        return null;
    }

    /// <summary>The kurin's number out of «14», «14 курінь» or «к. ч. 14».</summary>
    public static int? KurinNumber(string? raw)
    {
        var text = TextRules.TrimOrNull(raw);
        if (text is null)
        {
            return null;
        }

        var digits = new string(text.TakeWhile(char.IsDigit).ToArray());
        if (digits.Length == 0)
        {
            digits = new string(text.SkipWhile(character => !char.IsDigit(character))
                .TakeWhile(char.IsDigit)
                .ToArray());
        }

        return int.TryParse(digits, out var number) ? number : null;
    }
}

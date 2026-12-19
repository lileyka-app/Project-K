using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.Shared;

namespace ProjectK.Common.Rules.Shared;

/// <summary>
/// What each ступінь is called, once, for everything the backend prints: the реєстр on screen,
/// the .xlsx it exports, and the звіт куреня in PDF.
/// <para>
/// It used to be called three different things — the report said «Прихильник», the registry
/// column said «Прихильник» too but «Заприсяження» for <see cref="PlastLevel.Uchasnyk"/>, and
/// the member card said «пл. прих.». Three tables meant three answers to one question, and a
/// провід reading the реєстр beside the звіт had to work out that they meant the same person.
/// These are the forms a провід actually writes.
/// </para>
/// <para>
/// <see cref="PlastLevel.Entry"/> is «пл. неім.» and not «Вступ до Пласту»: joining is when a
/// person becomes a пластун неіменований, so that date is the ступінь's date, not a separate
/// row standing before the ladder.
/// </para>
/// <para>
/// The order a person passes the ступені in, and which of them a kurin of a given branch
/// normally records. Order lives here rather than in the enum because the enum's numbers are
/// storage and cannot be reordered — see <see cref="PlastLevel"/>.
/// </para>
/// <para>
/// Which catalogue ступінь a <see cref="PlastLevel"/> is, for a пластун or a пластунка: the catalogue
/// draws them apart («Старший пластун», «Старша пластунка»), the ladder does not.
/// </para>
/// </summary>
public static class PlastLevelRules
{
    /// <summary>The ступінь's name, or its enum name if a new one was added and not named here.</summary>
    public static string Of(PlastLevel level) => Labels.GetValueOrDefault(level, level.ToString());

    /// <summary>
    /// One person's current ступінь: a скоб reads «пл. скоб» for a пластун and «пл. вірл.» for a пластунка,
    /// and a старший пластун with a скоб from УПЮ (<see cref="PlastLevelRules.CarriedSkob"/>) is «ст. пл. скоб»
    /// or «ст. пл. вірл.». Headings that cover everyone keep <see cref="Of(PlastLevel)"/>.
    /// </summary>
    public static string Of(PlastLevel level, PlastLevel? carriedSkob, bool isPlastunka = false) => (level, carriedSkob) switch
    {
        (PlastLevel.Skob or PlastLevel.HetmanskiySkob, _) => $"пл. {SkobShortName(level, isPlastunka)}",
        (PlastLevel.Starshoplastun, PlastLevel.Skob or PlastLevel.HetmanskiySkob) => $"ст. пл. {SkobShortName(carriedSkob.Value, isPlastunka)}",
        _ => Of(level)
    };

    private static string SkobShortName(PlastLevel skob, bool isPlastunka) => (skob, isPlastunka) switch
    {
        (PlastLevel.HetmanskiySkob, false) => "гетьм. скоб",
        (PlastLevel.HetmanskiySkob, true) => "гетьм. вірл.",
        (_, false) => "скоб",
        (_, true) => "вірл."
    };

    private static readonly IReadOnlyDictionary<PlastLevel, string> Labels =
        new Dictionary<PlastLevel, string>
        {
            [PlastLevel.Entry] = "пл. неім.",
            [PlastLevel.Prykhylnyk] = "пл. прих.",
            [PlastLevel.Uchasnyk] = "пл. уч.",
            [PlastLevel.Rozviduvach] = "пл. розв.",
            [PlastLevel.Skob] = "пл. скоб / вірл.",
            [PlastLevel.HetmanskiySkob] = "пл. гетьм. скоб / вірл.",
            [PlastLevel.Starshoplastun] = "ст. пл.",
            [PlastLevel.Senior] = "пл. сен.",
            [PlastLevel.SeniorPratsi] = "пл. сен. праці",
            [PlastLevel.SeniorDovirja] = "пл. сен. довір'я",
            [PlastLevel.SeniorKerivnytstva] = "пл. сен. керівництва"
        };

    /// <summary>Every ступінь, in the order it is reached.</summary>
    public static readonly IReadOnlyList<PlastLevel> InOrder =
    [
        PlastLevel.Entry,
        PlastLevel.Prykhylnyk,
        PlastLevel.Uchasnyk,
        PlastLevel.Rozviduvach,
        PlastLevel.Skob,
        PlastLevel.HetmanskiySkob,
        PlastLevel.Starshoplastun,
        PlastLevel.Senior,
        PlastLevel.SeniorPratsi,
        PlastLevel.SeniorDovirja,
        PlastLevel.SeniorKerivnytstva
    ];

    private static readonly IReadOnlyList<PlastLevel> ThroughYouth =
    [
        PlastLevel.Entry,
        PlastLevel.Prykhylnyk,
        PlastLevel.Uchasnyk,
        PlastLevel.Rozviduvach,
        PlastLevel.Skob,
        PlastLevel.HetmanskiySkob
    ];

    private static readonly IReadOnlyList<PlastLevel> ThroughSenior =
    [
        .. ThroughYouth,
        PlastLevel.Starshoplastun
    ];

    private static readonly IReadOnlyList<PlastLevel> SeniorLevels =
    [
        PlastLevel.Senior,
        PlastLevel.SeniorPratsi,
        PlastLevel.SeniorDovirja,
        PlastLevel.SeniorKerivnytstva
    ];

    /// <summary>The branch a ступінь belongs to: старший пластун is УСП, a сеніор's ступені are УПС, the rest УПЮ.</summary>
    public static Ulad BranchOf(PlastLevel level) => level switch
    {
        PlastLevel.Starshoplastun => Ulad.USP,
        _ when SeniorLevels.Contains(level) => Ulad.UPS,
        _ => Ulad.UPYu
    };

    /// <summary>
    /// Whether a УПЮ kurin counts this person among its юнацтво by ступінь: everyone outside its кадра, and
    /// anyone in it who still holds a youth ступінь. Пласт counts a юначка who leads a гурток as юнацтво,
    /// wherever the registry lists her; a впорядник without a ступінь or above УПЮ stays out.
    /// </summary>
    public static bool CountsAsYouth(bool isStaff, PlastLevel? latest)
        => !isStaff || (latest is { } level && BranchOf(level) == Ulad.UPYu);

    /// <summary>The highest ступінь by its place on the ladder, not by its number; null when there is none.</summary>
    public static PlastLevel? Highest(IEnumerable<PlastLevel> levels)
    {
        var all = levels.ToList();
        return all.Count == 0 ? null : all.MaxBy(Rank);
    }

    private static int Rank(PlastLevel level)
    {
        for (var i = 0; i < InOrder.Count; i++)
        {
            if (InOrder[i] == level)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// The branch of the person themselves where they are looked at. A senior ступінь outweighs the
    /// kurin: a впорядник in a УПЮ kurin is a старший пластун or a сеніор, and the youth programme is
    /// not theirs. Without one, the kurin's branch decides. The same rule the card draws on screen.
    /// </summary>
    public static Ulad PersonalUlad(IEnumerable<PlastLevel> levels, Ulad? membershipBranch)
    {
        var levelBranch = Highest(levels) is { } top ? BranchOf(top) : Ulad.UPYu;
        return levelBranch != Ulad.UPYu ? levelBranch : membershipBranch ?? Ulad.UPYu;
    }

    /// <summary>
    /// What a kurin of this branch is shown by default. Cumulative on purpose: a УПС kurin still
    /// wants to see when its people were заприсяжені. This is a **default**, not a restriction —
    /// the провід turns individual columns on and off from there.
    /// </summary>
    public static IReadOnlyList<PlastLevel> DefaultFor(Ulad branch)
        => branch switch
        {
            Ulad.USP => ThroughSenior,
            Ulad.UPS => InOrder,
            _ => ThroughYouth
        };

    /// <summary>
    /// The ступені a kurin counts its people by: from where its own branch begins. Unlike
    /// <see cref="DefaultFor"/> this is not cumulative: a person stands at one ступінь now, and a
    /// senior kurin has no one at a youth one — anyone who is lands in the «інший» row.
    /// </summary>
    public static IReadOnlyList<PlastLevel> TallyFor(Ulad branch)
        => branch switch
        {
            Ulad.USP => [PlastLevel.Starshoplastun, .. SeniorLevels],
            Ulad.UPS => SeniorLevels,
            _ => ThroughYouth
        };

    private static readonly IReadOnlyDictionary<PlastLevel, (string Plastun, string Plastunka)> Ids =
        new Dictionary<PlastLevel, (string, string)>
        {
            [PlastLevel.Prykhylnyk] = ("upyu-prykhylnyk", "upyu-prykhylnytsia"),
            [PlastLevel.Uchasnyk] = ("upyu-uchasnyk", "upyu-uchasnytsia"),
            [PlastLevel.Rozviduvach] = ("upyu-rozviduvach", "upyu-rozviduvachka"),
            [PlastLevel.Skob] = ("upyu-skob", "upyu-virlytsia"),
            [PlastLevel.HetmanskiySkob] = ("upyu-hetmanskyi-skob", "upyu-hetmanska-virlytsia"),
            [PlastLevel.Starshoplastun] = ("usp-starshyi-plastun", "usp-starsha-plastunka"),
            [PlastLevel.Senior] = ("ups-senior-prykhylnyk", "ups-seniorka-prykhylnytsia"),
            [PlastLevel.SeniorPratsi] = ("ups-senior-pratsi", "ups-seniorka-pratsi"),
            [PlastLevel.SeniorDovirja] = ("ups-senior-doviria", "ups-seniorka-doviria"),
            [PlastLevel.SeniorKerivnytstva] = ("ups-senior-kerivnytstva", "ups-seniorka-kerivnytstva"),
        };

    /// <summary>
    /// The скоб a старший пластун carries from УПЮ — the гетьманський before the plain one; null without
    /// either. It goes with the ступінь: «ст. пл. скоб», drawn as the скоб.
    /// </summary>
    public static PlastLevel? CarriedSkob(IEnumerable<PlastLevel> held)
    {
        var levels = held.ToHashSet();
        if (levels.Contains(PlastLevel.HetmanskiySkob))
        {
            return PlastLevel.HetmanskiySkob;
        }
        return levels.Contains(PlastLevel.Skob) ? PlastLevel.Skob : null;
    }

    /// <summary>How the carried скоб reads after «Старший пластун» or «Старша пластунка».</summary>
    public static string CarriedSkobName(PlastLevel skob, bool isPlastunka) => (skob, isPlastunka) switch
    {
        (PlastLevel.HetmanskiySkob, false) => "гетьманський скоб",
        (PlastLevel.HetmanskiySkob, true) => "гетьманська вірлиця",
        (_, false) => "скоб",
        (_, true) => "вірлиця"
    };

    /// <summary>The catalogue id, or null for a level with no відзнака (<see cref="PlastLevel.Entry"/>).</summary>
    public static string? CatalogId(PlastLevel level, bool isPlastunka)
    {
        if (!Ids.TryGetValue(level, out var ids))
        {
            return null;
        }
        return isPlastunka ? ids.Plastunka : ids.Plastun;
    }
}

using System.Globalization;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.KurinModule;

namespace ProjectK.Common.Rules.KurinModule;

/// <summary>
/// How a гілка and a senior kurin's numbers read in a letter or a notification. The web mirrors it in
/// <c>kurin-label.function.ts</c>.
/// <para>
/// Which гілки a kurin may hold together. A УПЮ kurin is УПЮ alone; a senior kurin is УСП, УПС or
/// both. Nothing mixes юнацтво with the older гілки: that would be two kurins, not one.
/// </para>
/// <para>
/// A person stands in one УСП or УПС kurin at most, as in Пласт. Alongside it they may be a впорядник
/// of an УПЮ kurin, or still a юнак there while moving up; another senior kurin takes them only by
/// «перевести».
/// </para>
/// </summary>
public static class KurinUladRules
{
    public static string Label(Ulad branch) => branch switch
    {
        Ulad.USP => "УСП",
        Ulad.UPS => "УПС",
        _ => "УПЮ"
    };

    /// <summary>«5-й курінь УСП · 20-й курінь УПС».</summary>
    public static string DescribeSenior(IEnumerable<KurinNumberingDto> branches)
        => string.Join(" · ", KurinUladRules.Ordered(branches, b => b.Branch)
            .Select(b => b.Number is int number ? $"{number}-й курінь {Label(b.Branch)}" : $"курінь {Label(b.Branch)}"));

    /// <summary>
    /// A kurin in a line of text, as the web's <c>kurinBranchesName</c> lower-cased: «к. ч. 47»,
    /// «підг. курінь», or a senior kurin by its гілки, «5-й курінь УСП».
    /// </summary>
    public static string InText(ProjectK.Common.Entities.KurinModule.Kurin kurin) => InText(NumberingOf(kurin));

    /// <inheritdoc cref="InText(ProjectK.Common.Entities.KurinModule.Kurin)"/>
    public static string InText(IReadOnlyCollection<KurinNumberingDto> branches)
    {
        var senior = branches.Where(b => KurinUladRules.IsSenior(b.Branch)).ToList();
        if (senior.Count > 0)
        {
            return DescribeSenior(senior);
        }

        return branches.FirstOrDefault()?.Number is int number ? $"к. ч. {number}" : "підг. курінь";
    }

    /// <summary>The kurin's гілки, or its main one alone when the rows were not read.</summary>
    public static IReadOnlyList<KurinNumberingDto> NumberingOf(ProjectK.Common.Entities.KurinModule.Kurin kurin)
        => kurin.Numbering() is { Count: > 0 } numbering ? numbering : [new KurinNumberingDto(kurin.Branch, kurin.Number)];

    /// <summary>The kurin's number in a downloaded file's name, or <c>pidhotovchyi</c> for a підготовчий курінь.</summary>
    public static string InFileName(int? number) => number?.ToString(CultureInfo.InvariantCulture) ?? "pidhotovchyi";

    /// <summary>The order гілки are listed and shown in; the first one a kurin holds is its main гілка.</summary>
    private static readonly Ulad[] Order = [Ulad.UPYu, Ulad.USP, Ulad.UPS];

    public const string InvalidCode = "InvalidKurinBranches";
    public const string InvalidMessage = "A kurin is either УПЮ alone, or УСП, УПС or both, each named once.";

    public static bool IsSenior(Ulad branch) => branch is Ulad.USP or Ulad.UPS;

    public static bool IsValid(IReadOnlyCollection<Ulad> branches)
    {
        if (branches.Count == 0 || branches.Distinct().Count() != branches.Count)
        {
            return false;
        }

        return branches.All(IsSenior) || (branches.Count == 1 && branches.Single() == Ulad.UPYu);
    }

    /// <summary>The items in the order their гілки are shown.</summary>
    public static IEnumerable<T> Ordered<T>(IEnumerable<T> items, Func<T, Ulad> branchOf)
        => items.OrderBy(item => Array.IndexOf(Order, branchOf(item)));

    /// <summary>Whether joining a kurin of <paramref name="toBranch"/> would put the person in a second senior kurin.</summary>
    /// <param name="otherOpenBranches">The main гілки of the kurins they stand in now, the joined one left out.</param>
    public static bool WouldStandInTwo(Ulad toBranch, IEnumerable<Ulad> otherOpenBranches)
        => KurinUladRules.IsSenior(toBranch) && otherOpenBranches.Any(KurinUladRules.IsSenior);
}

using ProjectK.Common.Enums.KurinModule;

namespace ProjectK.Common.Rules.KurinModule;

/// <summary>
/// Which гілки a kurin may hold together. A УПЮ kurin is УПЮ alone; a senior kurin is УСП, УПС or
/// both. Nothing mixes юнацтво with the older гілки: that would be two kurins, not one.
/// </summary>
public static class KurinUladSetRules
{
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
}

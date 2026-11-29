using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Rules.KurinModule;

namespace ProjectK.Common.Rules.MemberModule;

/// <summary>
/// Who counts as a senior: a person who stands in a УСП or УПС kurin now and is no longer a юнак
/// anywhere. Their probes, вмілості and УПЮ відзначення are then a closed youth record, which access
/// guards harder and the award form treats as theirs.
/// <para>
/// When a person is an adult: what gives them rights over themselves — sharing their own card,
/// recording their own senior відзначення. The one place the age of 18 is counted.
/// </para>
/// </summary>
public static class SeniorStandingRules
{
    /// <summary>
    /// Whether the open memberships make the person a senior. While they are still a юнак in an УПЮ
    /// kurin, they are a юнак, whatever else they are too.
    /// </summary>
    public static bool StandsInSeniorKurin(IReadOnlyCollection<MembershipUladRowModel> open)
        => open.Any(row => KurinUladRules.IsSenior(row.Branch))
           && !open.Any(row => row.Branch == Ulad.UPYu && row.Kind == MembershipKind.Youth);

    /// <summary>The age a person comes of age at.</summary>
    public const int AdultAge = 18;

    /// <summary>
    /// Whether someone born on <paramref name="born"/> is an adult on <paramref name="today"/>. No date,
    /// or the empty one a record without a birthday carries, means a minor.
    /// </summary>
    public static bool IsAdult(DateOnly? born, DateOnly today) =>
        born is { } date && date != default && date.AddYears(AdultAge) <= today;
}

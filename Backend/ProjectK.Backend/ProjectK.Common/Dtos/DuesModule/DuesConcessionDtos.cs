using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.DuesModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Models.DuesModule;
using ProjectK.Common.Rules.KraiModule;

namespace ProjectK.Common.Dtos.DuesModule;

/// <summary>A пільга of the край given to a person, with its rule as it was when given.</summary>
public sealed record DuesConcessionGrantDto
{
    public required Guid GrantKey { get; init; }
    public required string ConcessionKey { get; init; }
    public required string Name { get; init; }
    public required string Kind { get; init; }
    public required decimal Value { get; init; }
    public required IReadOnlyList<string> AppliesTo { get; init; }
    public required QuarterDto FromQuarter { get; init; }
    public required QuarterDto? ToQuarter { get; init; }
    public required string? Reason { get; init; }
    public required bool IsActiveNow { get; init; }
}

/// <summary>
/// How a пільга of the край changes a quarter's full вкладка: a percent off, a sum off, or nothing
/// to pay, on the parts it names. The same rule is kept on the край's profile and copied onto each
/// person it is given to.
/// </summary>
public sealed record DuesConcessionRuleDto(string Key, string Name, string Kind, decimal Value, DuesParts Parts)
{
    /// <summary>
    /// The quarter's вкладка with the пільга. A sum off is shared between the parts it names in
    /// proportion to them, so no part goes below zero and the cents add up.
    /// </summary>
    public DuesAmountModel Apply(DuesAmountModel full)
    {
        var stanytsia = Covers(DuesParts.Stanytsia) ? full.Stanytsia : 0;
        var krai = Covers(DuesParts.Krai) ? full.Krai : 0;
        var kurin = Covers(DuesParts.Kurin) ? full.Kurin : 0;
        var group = Covers(DuesParts.Group) ? full.Group : 0;
        var covered = stanytsia + krai + kurin + group;
        if (covered <= 0)
        {
            return full;
        }

        var off = Kind switch
        {
            KraiDuesRules.Exempt => covered,
            KraiDuesRules.Amount => Math.Min(Value, covered),
            _ => Round(covered * Math.Clamp(Value, 0, 100) / 100)
        };

        // Shared out part by part; the last covered part takes what rounding left.
        var parts = new[] { stanytsia, krai, kurin, group };
        var cuts = new decimal[parts.Length];
        var last = Array.FindLastIndex(parts, part => part > 0);
        var given = 0m;
        for (var i = 0; i < parts.Length; i++)
        {
            if (parts[i] <= 0)
            {
                continue;
            }

            cuts[i] = Math.Min(parts[i], i == last ? off - given : Round(off * parts[i] / covered));
            given += cuts[i];
        }

        return new DuesAmountModel(
            full.Stanytsia - cuts[0],
            full.Kurin - cuts[2],
            full.Group - cuts[3],
            full.Krai - cuts[1]);
    }

    private bool Covers(DuesParts part) => (Parts & part) == part;

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    /// <summary>The parts named in a profile, as flags; a name this Lilejka does not know is left out.</summary>
    public static DuesParts PartsOf(IEnumerable<string>? names)
    {
        var parts = DuesParts.None;
        foreach (var name in names ?? [])
        {
            parts |= name?.Trim().ToLowerInvariant() switch
            {
                KraiDuesRules.PartStanytsia => DuesParts.Stanytsia,
                KraiDuesRules.PartKrai => DuesParts.Krai,
                KraiDuesRules.PartKurin => DuesParts.Kurin,
                KraiDuesRules.PartGroup => DuesParts.Group,
                _ => DuesParts.None
            };
        }

        return parts;
    }
}

/// <summary>A пільга the край offers: what the гурток may give.</summary>
public sealed record KraiConcessionDto
{
    public required string Key { get; init; }
    public required string Name { get; init; }
    public required string Kind { get; init; }
    public required decimal Value { get; init; }
    public required IReadOnlyList<string> AppliesTo { get; init; }
}

/// <summary>What the край's пільги took off the вкладка of its kurins in one quarter.</summary>
public sealed record KraiConcessionReportDto
{
    public required string KraiCode { get; init; }
    public required string KraiName { get; init; }
    public required string Currency { get; init; }
    public required string NumberLocale { get; init; }
    public required QuarterDto Quarter { get; init; }
    public required int KurinCount { get; init; }
    public required IReadOnlyList<KraiConcessionReportItemDto> Concessions { get; init; }
}

/// <summary>
/// One kurin in a row. <see cref="Number"/> is its own in its улад, so <see cref="Branch"/> and
/// <see cref="Branches"/> tell 5-й курінь УПЮ from 5-й курінь УСП.
/// </summary>
public sealed record KraiConcessionReportKurinDto
{
    public required Guid KurinKey { get; init; }
    public required int? Number { get; init; }
    public required Ulad Branch { get; init; }
    public required IReadOnlyList<KurinNumberingDto> Branches { get; init; }
    public required string? NamedAfter { get; init; }
    public required int People { get; init; }
    public required decimal Reduction { get; init; }
}

public sealed record KraiConcessionReportItemDto
{
    public required string Key { get; init; }
    public required string Name { get; init; }
    public required int People { get; init; }

    /// <summary>How much lower each part came out than without the край's пільги.</summary>
    public required DuesAmountDto Reduction { get; init; }

    public required IReadOnlyList<KraiConcessionReportKurinDto> Kurins { get; init; }
}

/// <summary>A пільга of the край given to one membership, from a quarter on, with or without an end.</summary>
public sealed class GrantDuesConcessionRequest
{
    public string ConcessionKey { get; set; } = string.Empty;
    public QuarterRequest FromQuarter { get; set; } = new();
    public QuarterRequest? ToQuarter { get; set; }
    public string? Reason { get; set; }
}

/// <summary>A пільга switched on or off for one membership, from a quarter on.</summary>
public sealed class SetDuesConcessionRequest
{
    public QuarterRequest FromQuarter { get; set; } = new();
    public bool IsConcession { get; set; }
}

/// <summary>A given пільга's end and reason changed; its rule and start stay.</summary>
public sealed class UpdateDuesConcessionGrantRequest
{
    public QuarterRequest? ToQuarter { get; set; }
    public string? Reason { get; set; }
}

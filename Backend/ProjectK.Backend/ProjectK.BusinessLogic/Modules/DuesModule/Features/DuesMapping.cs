using ProjectK.BusinessLogic.Modules.DuesModule.Rules;
using ProjectK.Common.Dtos.DuesModule;
using ProjectK.Common.Entities.DuesModule;
using ProjectK.Common.Enums.DuesModule;
using ProjectK.Common.Models.DuesModule;
using ProjectK.Common.Rules.DuesModule;
using ProjectK.Common.Rules.KraiModule;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Features;

/// <summary>The dues read models as every box shows them: a гурток's, the kurin's and a person's own.</summary>
internal static class DuesMapping
{
    public static QuarterDto ToDto(this DuesQuarterModel quarter) => new() { Year = quarter.Year, Number = quarter.Number };

    public static DuesAmountDto ToDto(this DuesAmountModel amount) => new()
    {
        Stanytsia = amount.Stanytsia,
        Krai = amount.Krai,
        Kurin = amount.Kurin,
        Group = amount.Group,
        Total = amount.Total
    };

    /// <summary>A rate with its статті; a rate set before статті existed shows the three standard ones.</summary>
    public static KurinDuesRateDto ToDto(this KurinDuesRate rate) => new()
    {
        FromQuarter = DuesQuarterModel.FromIndex(rate.FromQuarter).ToDto(),
        TagKey = rate.TagKey,
        Articles = (rate.Articles.Count > 0
                ? rate.Articles
                : KurinDuesArticleRules.Standard(rate.StanytsiaFull, rate.StanytsiaReduced, rate.KurinShare))
            .Select(a => new DuesArticleDto
            {
                Name = a.Name,
                Recipient = a.Recipient,
                Amount = a.Amount,
                ReducedAmount = a.ReducedAmount
            })
            .ToList(),
        StanytsiaFull = rate.StanytsiaFull,
        StanytsiaReduced = rate.StanytsiaReduced,
        KurinShare = rate.KurinShare,
        KurinReduced = rate.KurinReduced ?? rate.KurinShare,
        KraiFull = rate.KraiFull,
        KraiReduced = rate.KraiReduced
    };

    public static KraiConcessionDto ToDto(this DuesConcessionRuleDto rule) => new()
    {
        Key = rule.Key,
        Name = rule.Name,
        Kind = rule.Kind,
        Value = rule.Value,
        AppliesTo = PartNames(rule.Parts)
    };

    public static DuesConcessionGrantDto ToDto(this DuesConcessionGrant grant, DuesQuarterModel current) => new()
    {
        GrantKey = grant.DuesConcessionGrantKey,
        ConcessionKey = grant.ConcessionKey,
        Name = grant.Name,
        Kind = grant.Kind,
        Value = grant.Value,
        AppliesTo = PartNames(grant.Parts),
        FromQuarter = DuesQuarterModel.FromIndex(grant.FromQuarter).ToDto(),
        ToQuarter = grant.ToQuarter is { } end ? DuesQuarterModel.FromIndex(end).ToDto() : null,
        Reason = grant.Reason,
        IsActiveNow = grant.AppliesTo(current)
    };

    /// <summary>Every пластовий рік from the one <paramref name="first"/> falls in to today's, newest first.</summary>
    public static IReadOnlyList<PlastYearDto> Years(DuesQuarterModel first, DuesQuarterModel current)
    {
        var years = new List<PlastYearDto>();
        for (var year = PlastYearRules.Of(current); year >= PlastYearRules.Of(first); year--)
        {
            years.Add(new PlastYearDto
            {
                StartYear = year,
                Label = PlastYearRules.Label(year),
                Quarters = PlastYearRules.QuartersOf(year).Select(ToDto).ToList()
            });
        }

        return years;
    }

    private static IReadOnlyList<string> PartNames(DuesParts parts) =>
    [
        .. (parts & DuesParts.Stanytsia) != 0 ? [KraiDuesRules.PartStanytsia] : Array.Empty<string>(),
        .. (parts & DuesParts.Krai) != 0 ? [KraiDuesRules.PartKrai] : Array.Empty<string>(),
        .. (parts & DuesParts.Kurin) != 0 ? [KraiDuesRules.PartKurin] : Array.Empty<string>(),
        .. (parts & DuesParts.Group) != 0 ? [KraiDuesRules.PartGroup] : Array.Empty<string>()
    ];
}

namespace ProjectK.Common.Models.ScoreModule;

/// <summary>Days to total, both ends inclusive: a пластовий рік or a stage.</summary>
public readonly record struct ScorePeriodModel(DateOnly From, DateOnly To)
{
    public bool Contains(DateOnly day) => day >= From && day <= To;
}

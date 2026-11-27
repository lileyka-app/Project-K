namespace ProjectK.Common.Models.DuesModule;

/// <summary>
/// One membership's вкладка in one гурток. A person moved between гуртки has one per гурток: the
/// гурткова частина of an old debt stays with the гурток it arose in.
/// </summary>
public sealed record DuesAccountModel(
    Guid MembershipKey,
    Guid? GroupKey,
    IReadOnlyList<DuesAccountQuarterModel> Quarters,
    decimal Payments)
{
    public decimal Charged => Quarters.Sum(q => q.Charged.Total);

    /// <summary>Payments less charges: negative is debt, positive a surplus that pays what comes next.</summary>
    public decimal Balance => Payments - Charged;

    public DuesAmountModel Allocated => new(
        Quarters.Sum(q => q.Paid.Stanytsia),
        Quarters.Sum(q => q.Paid.Kurin),
        Quarters.Sum(q => q.Paid.Group),
        Quarters.Sum(q => q.Paid.Krai));
}

/// <summary>One quarter of one account: what fell due, what of it is paid, and with what пільга.</summary>
public sealed record DuesAccountQuarterModel(
    DuesQuarterModel Quarter,
    DuesAmountModel Charged,
    DuesAmountModel Paid,
    bool IsConcession)
{
    /// <summary>The tag whose rate priced the quarter; null for the kurin's rate for everyone.</summary>
    public Guid? RateTagKey { get; init; }

    /// <summary>The пільга of the край that set the quarter's amount; null when none of them did.</summary>
    public string? ConcessionName { get; init; }

    /// <summary>Zero when paid up, negative while owed. Never positive: a surplus is the account's.</summary>
    public decimal Balance => Paid.Total - Charged.Total;
}

namespace ProjectK.Common.Models.DuesModule;

/// <summary>What is in a box, and how much of it is the box's own to spend.</summary>
public sealed record CashBoxModel(decimal Cash, decimal Card, decimal ToForward)
{
    public decimal Total => Cash + Card;

    /// <summary>
    /// What people have paid for quarters not charged yet, in a kurin's own box: it is theirs until the
    /// quarters come, and then partly the станиця's and the край's.
    /// </summary>
    public decimal Ahead { get; init; }

    /// <summary>Total less what has to go up and what is paid ahead — the money the box may spend.</summary>
    public decimal Own => Total - ToForward - Ahead;
}

/// <summary>A гурток's box, and the transfers to the kurin that have not been confirmed yet.</summary>
public sealed record GroupCashBoxModel(Guid GroupKey, CashBoxModel Box, decimal InTransit);

/// <summary>How one гурток stands with the kurin: what it owes up, what it handed over, what arrived.</summary>
public sealed record GroupHandoverModel(
    Guid GroupKey,
    decimal OwedUp,
    decimal Transferred,
    decimal Received)
{
    /// <summary>Collected for the станиця and the kurin but not handed over yet.</summary>
    public decimal Outstanding => OwedUp - Transferred;
}

/// <summary>
/// The kurin's own box and how each гурток stands with it. <see cref="CashBoxModel.ToForward"/> is
/// <see cref="ToStanytsia"/> and <see cref="ToKrai"/> together.
/// </summary>
public sealed record KurinCashBoxModel(CashBoxModel Box, IReadOnlyList<GroupHandoverModel> Handovers, decimal ToStanytsia = 0, decimal ToKrai = 0);

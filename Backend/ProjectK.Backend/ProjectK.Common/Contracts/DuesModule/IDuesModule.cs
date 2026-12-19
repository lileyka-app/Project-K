using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.ProbesAndBadgesModule;

namespace ProjectK.Common.Contracts.DuesModule;

/// <summary>
/// The dues module's door: what it tells others about who has paid, and what money waits on the провід. The whole of the way in: nobody
/// outside reads a box or a balance, and a quarter counts as paid only by the ledger's own rules.
/// </summary>
public interface IDuesModule
{
    /// <summary>
    /// Every quarter already over that a membership of the kurin closed with nothing owed — paid in
    /// full by the end of it, surplus or not. The running quarter is never among them.
    /// </summary>
    Task<IReadOnlyCollection<PaidQuarterModel>> GetPaidQuartersAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// What the given memberships of the kurin still owe it for quarters already behind them, all
    /// their accounts together. The running quarter is left out whichever way the kurin pays: unpaid,
    /// its charge is dropped when they leave (see <c>DuesLeavingQuarterEventHandler</c>), so it is not a debt that
    /// keeps them. Zero when they are square.
    /// </summary>
    Task<decimal> GetOwedAsync(Guid kurinKey, IReadOnlyCollection<Guid> membershipKeys, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether these memberships of the kurin carry anything in the ledger: a charge, a payment, a
    /// surplus. Such a membership is not deleted from the archive: its money would stay under a key
    /// nobody has any more.
    /// </summary>
    Task<bool> HasLedgerAsync(Guid kurinKey, IReadOnlyCollection<Guid> membershipKeys, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether a гурток's box is square: no money in it, nothing still owed up to the kurin, and no
    /// account of the гурток in debt. Only then may the гурток be dissolved — after that its box is
    /// no longer read.
    /// </summary>
    Task<bool> IsGroupCashBoxSettledAsync(Guid kurinKey, Guid groupKey, CancellationToken cancellationToken = default);

    /// <summary>Money in the viewer's kurin waiting for them to acknowledge or verify; empty when nothing is theirs to do.</summary>
    Task<IReadOnlyList<PendingDutyModel>> GetDutiesAsync(DutyViewerModel viewer, CancellationToken cancellationToken = default);
}

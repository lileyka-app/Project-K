using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Models.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Services;

/// <inheritdoc />
/// <remarks>
/// A quarter is paid when the ledger leaves it with no balance owed — and the ledger pays the oldest
/// quarter first, so a quarter paid is one every quarter before it is paid too. Charges are brought
/// up to date first, as every read of the box does.
/// </remarks>
internal sealed class DuesReadService
{
    private readonly DuesLedgerService _ledgers;
    private readonly TimeProvider _time;
    private readonly IKraiModule _profiles;
    private readonly DuesKraiService _krai;

    public DuesReadService(DuesLedgerService ledgers, TimeProvider time, IKraiModule profiles, DuesKraiService krai)
    {
        _ledgers = ledgers;
        _time = time;
        _profiles = profiles;
        _krai = krai;
    }

    public async Task<IReadOnlyCollection<PaidQuarterModel>> GetPaidQuartersAsync(Guid kurinKey, CancellationToken cancellationToken = default)
    {
        var ledger = await _ledgers.OpenAsync(kurinKey, cancellationToken);

        var current = (await _krai.ForKurinAsync(kurinKey, cancellationToken)).QuarterOf(_time.GetUtcNow());
        return ledger.Accounts()
            .SelectMany(account => account.Quarters
                .Where(q => q.Quarter < current && q.Charged.Total > 0 && q.Balance >= 0)
                .Select(q => new PaidQuarterModel(account.MembershipKey, q.Quarter.Index, q.Quarter.Next().FirstDay.AddDays(-1))))
            .Distinct()
            .ToList();
    }

    public async Task<decimal> GetOwedAsync(Guid kurinKey, IReadOnlyCollection<Guid> membershipKeys, CancellationToken cancellationToken = default)
    {
        if (membershipKeys.Count == 0)
        {
            return 0;
        }

        var ledger = await _ledgers.OpenAsync(kurinKey, cancellationToken);
        var current = (await _krai.ForKurinAsync(kurinKey, cancellationToken)).QuarterOf(_time.GetUtcNow());
        return ledger.Accounts()
            .Where(account => membershipKeys.Contains(account.MembershipKey))
            .SelectMany(account => account.Quarters)
            .Where(q => q.Quarter < current && q.Balance < 0)
            .Sum(q => -q.Balance);
    }

    public async Task<bool> HasLedgerAsync(Guid kurinKey, IReadOnlyCollection<Guid> membershipKeys, CancellationToken cancellationToken = default)
    {
        if (membershipKeys.Count == 0)
        {
            return false;
        }

        var ledger = await _ledgers.OpenAsync(kurinKey, cancellationToken);
        return ledger.Accounts().Any(account => membershipKeys.Contains(account.MembershipKey) && (account.Charged != 0 || account.Payments != 0));
    }

    public async Task<bool> IsGroupCashBoxSettledAsync(Guid kurinKey, Guid groupKey, CancellationToken cancellationToken = default)
    {
        var ledger = await _ledgers.OpenAsync(kurinKey, cancellationToken);
        var accounts = ledger.Accounts();
        var handover = ledger.KurinCashBox(accounts).Handovers.FirstOrDefault(h => h.GroupKey == groupKey);
        return ledger.GroupCashBox(groupKey, accounts).Box.Total == 0
               && (handover is null || handover.Outstanding == 0)
               && !accounts.Any(account => account.GroupKey == groupKey && account.Balance < 0);
    }
}

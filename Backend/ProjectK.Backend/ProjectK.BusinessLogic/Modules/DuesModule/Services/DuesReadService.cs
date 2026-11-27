using ProjectK.BusinessLogic.Modules.DuesModule.Models;
using ProjectK.BusinessLogic.Modules.DuesModule.Rules;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.DuesModule;
using ProjectK.Common.Models.ProbesAndBadgesModule;
using ProjectK.Common.Rules.MemberModule;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Services;

/// <summary>
/// Every read of a kurin's dues: the ledger opened the way the box always is — charges brought up to the
/// current quarter first, then every rate, concession, charge and entry read once — the names it is shown
/// with, and the facts other modules ask of it.
/// </summary>
/// <remarks>
/// A quarter is paid when the ledger leaves it with no balance owed — and the ledger pays the oldest
/// quarter first, so a quarter paid is one every quarter before it is paid too.
/// </remarks>
internal sealed class DuesReadService
{
    private readonly IUnitOfWork _dues;
    private readonly IDuesChargeService _accrual;
    private readonly IKurinModule _kurin;
    private readonly IMemberModule _members;
    private readonly TimeProvider _time;
    private readonly IKraiModule _krai;

    public DuesReadService(IUnitOfWork dues, IDuesChargeService accrual, IKurinModule kurin, IMemberModule members, TimeProvider time, IKraiModule krai)
    {
        _dues = dues;
        _accrual = accrual;
        _kurin = kurin;
        _members = members;
        _time = time;
        _krai = krai;
    }

    /// <summary>The kurin's <see cref="KurinDuesModel"/>, charged up to the current quarter.</summary>
    public async Task<KurinDuesModel> OpenAsync(Guid kurinKey, CancellationToken cancellationToken)
    {
        await _accrual.ChargeKurinAsync(kurinKey, cancellationToken);
        return new KurinDuesModel(
            await _dues.KurinDuesRates.GetForKurinAsync(kurinKey, cancellationToken),
            await _dues.GroupDuesRates.GetForKurinAsync(kurinKey, cancellationToken),
            await _dues.DuesConcessions.GetForKurinAsync(kurinKey, cancellationToken),
            await _dues.DuesCharges.GetForKurinAsync(kurinKey, cancellationToken),
            await _dues.DuesEntries.GetForKurinAsync(kurinKey, cancellationToken),
            await _dues.DuesConcessionGrants.GetForKurinAsync(kurinKey, cancellationToken));
    }

    /// <summary>The names a kurin's dues are shown with, in one read each.</summary>
    public async Task<DuesNamesModel> NamesAsync(Guid kurinKey, CancellationToken cancellationToken)
    {
        var inKurin = (await _kurin.GetInKurinAsync(kurinKey, cancellationToken)).ToDictionary(m => m.MembershipKey);
        var people = (await _kurin.GetMembersInKurinAsync(kurinKey, cancellationToken)).Select(p => p.Person).ToList();

        // The kurin's people are those who stand in it now, but its dues still hold everyone who left
        // or moved on with a debt; read those by key, or their rows in «вибулі з боргом» say «—».
        var current = people.Select(p => p.MemberKey).ToHashSet();
        var leftKeys = inKurin.Values.Select(m => m.MemberKey).Where(key => !current.Contains(key)).Distinct().ToList();
        var left = leftKeys.Count == 0
            ? []
            : await _members.GetByKeysAsync(leftKeys, cancellationToken) ?? [];
        var named = people.Concat(left).ToList();

        return new DuesNamesModel(
            inKurin,
            MemberSummaryRules.ByMember(named),
            MemberSummaryRules.ByAccount(named),
            named.Where(p => p.UserKey.HasValue).GroupBy(p => p.MemberKey).ToDictionary(g => g.Key, g => g.First().UserKey!.Value),
            people.OrderBy(p => p.FullName).Select(p => new DuesMemberDto { MemberKey = p.MemberKey, FullName = p.FullName }).ToList());
    }

    public async Task<IReadOnlyCollection<PaidQuarterModel>> GetPaidQuartersAsync(Guid kurinKey, CancellationToken cancellationToken = default)
    {
        var ledger = await OpenAsync(kurinKey, cancellationToken);

        var current = (await _krai.GetForKurinAsync(kurinKey, cancellationToken)).ToDuesKrai().QuarterOf(_time.GetUtcNow());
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

        var ledger = await OpenAsync(kurinKey, cancellationToken);
        var current = (await _krai.GetForKurinAsync(kurinKey, cancellationToken)).ToDuesKrai().QuarterOf(_time.GetUtcNow());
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

        var ledger = await OpenAsync(kurinKey, cancellationToken);
        return ledger.Accounts().Any(account => membershipKeys.Contains(account.MembershipKey) && (account.Charged != 0 || account.Payments != 0));
    }

    public async Task<bool> IsGroupCashBoxSettledAsync(Guid kurinKey, Guid groupKey, CancellationToken cancellationToken = default)
    {
        var ledger = await OpenAsync(kurinKey, cancellationToken);
        var accounts = ledger.Accounts();
        var handover = ledger.KurinCashBox(accounts).Handovers.FirstOrDefault(h => h.GroupKey == groupKey);
        return ledger.GroupCashBox(groupKey, accounts).Box.Total == 0
               && (handover is null || handover.Outstanding == 0)
               && !accounts.Any(account => account.GroupKey == groupKey && account.Balance < 0);
    }
}

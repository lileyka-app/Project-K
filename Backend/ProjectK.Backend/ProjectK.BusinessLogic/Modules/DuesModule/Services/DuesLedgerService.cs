using ProjectK.BusinessLogic.Modules.DuesModule.Models;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Contracts.Shared;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Services;

/// <summary>
/// Opens a kurin's <see cref="DuesLedgerModel"/> the way every read of the box does: charges brought up to
/// the current quarter first, then every rate, concession, charge and entry of the kurin read once.
/// </summary>
internal sealed class DuesLedgerService
{
    private readonly IUnitOfWork _dues;
    private readonly IDuesAccrualService _accrual;

    public DuesLedgerService(IUnitOfWork dues, IDuesAccrualService accrual)
    {
        _dues = dues;
        _accrual = accrual;
    }

    public async Task<DuesLedgerModel> OpenAsync(Guid kurinKey, CancellationToken cancellationToken)
    {
        await _accrual.AccrueKurinAsync(kurinKey, cancellationToken);

        return new DuesLedgerModel(
            await _dues.KurinDuesRates.GetForKurinAsync(kurinKey, cancellationToken),
            await _dues.GroupDuesRates.GetForKurinAsync(kurinKey, cancellationToken),
            await _dues.DuesConcessions.GetForKurinAsync(kurinKey, cancellationToken),
            await _dues.DuesCharges.GetForKurinAsync(kurinKey, cancellationToken),
            await _dues.DuesEntries.GetForKurinAsync(kurinKey, cancellationToken),
            await _dues.DuesConcessionGrants.GetForKurinAsync(kurinKey, cancellationToken));
    }
}

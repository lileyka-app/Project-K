using ProjectK.BusinessLogic.Modules.DuesModule.Models;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Contracts.Shared;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Services;

/// <summary>
/// Opens a kurin's <see cref="KurinDuesModel"/> the way every read of the box does: charges brought up to
/// the current quarter first, then every rate, concession, charge and entry of the kurin read once.
/// </summary>
internal sealed class KurinDuesService
{
    private readonly IUnitOfWork _dues;
    private readonly IDuesChargeService _accrual;

    public KurinDuesService(IUnitOfWork dues, IDuesChargeService accrual)
    {
        _dues = dues;
        _accrual = accrual;
    }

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
}

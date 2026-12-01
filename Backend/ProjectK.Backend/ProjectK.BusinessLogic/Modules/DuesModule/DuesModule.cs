using ProjectK.BusinessLogic.Modules.DuesModule.Services;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Modules.DuesModule;

/// <summary>The door of вкладки: forwards to the module's read and duty services.</summary>
internal sealed class DuesModule(DuesReadService reads, DuesDutyService duties) : IDuesModule
{
    public Task<IReadOnlyCollection<PaidQuarterModel>> GetPaidQuartersAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        reads.GetPaidQuartersAsync(kurinKey, cancellationToken);

    public Task<decimal> GetOwedAsync(Guid kurinKey, IReadOnlyCollection<Guid> membershipKeys, CancellationToken cancellationToken = default) =>
        reads.GetOwedAsync(kurinKey, membershipKeys, cancellationToken);

    public Task<bool> HasLedgerAsync(Guid kurinKey, IReadOnlyCollection<Guid> membershipKeys, CancellationToken cancellationToken = default) =>
        reads.HasLedgerAsync(kurinKey, membershipKeys, cancellationToken);

    public Task<bool> IsGroupCashBoxSettledAsync(Guid kurinKey, Guid groupKey, CancellationToken cancellationToken = default) =>
        reads.IsGroupCashBoxSettledAsync(kurinKey, groupKey, cancellationToken);

    public Task<IReadOnlyList<PendingDutyModel>> GetDutiesAsync(DutyViewerModel viewer, CancellationToken cancellationToken = default) =>
        duties.GetDutiesAsync(viewer, cancellationToken);
}

using ProjectK.BusinessLogic.Modules.DuesModule.Services;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Modules.DuesModule;

/// <summary>The door of вкладки: forwards to the module's read and duty services.</summary>
/// <remarks>
/// Also registered as an <see cref="IDutySource"/>: «Справи» still collect every source, until they
/// ask each module's door instead (ARCH phase 7).
/// </remarks>
internal sealed class DuesModule : IDuesModule, IDutySource
{
    private readonly DuesReadService _reads;
    private readonly DuesDutyService _duties;

    public DuesModule(DuesReadService reads, DuesDutyService duties)
    {
        _reads = reads;
        _duties = duties;
    }

    public Task<IReadOnlyCollection<PaidQuarterModel>> GetPaidQuartersAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        _reads.GetPaidQuartersAsync(kurinKey, cancellationToken);

    public Task<decimal> GetOwedAsync(Guid kurinKey, IReadOnlyCollection<Guid> membershipKeys, CancellationToken cancellationToken = default) =>
        _reads.GetOwedAsync(kurinKey, membershipKeys, cancellationToken);

    public Task<bool> HasLedgerAsync(Guid kurinKey, IReadOnlyCollection<Guid> membershipKeys, CancellationToken cancellationToken = default) =>
        _reads.HasLedgerAsync(kurinKey, membershipKeys, cancellationToken);

    public Task<bool> GroupBoxSettledAsync(Guid kurinKey, Guid groupKey, CancellationToken cancellationToken = default) =>
        _reads.GroupBoxSettledAsync(kurinKey, groupKey, cancellationToken);

    public Task<IReadOnlyList<PendingDutyModel>> GetDutiesAsync(DutyViewerModel viewer, CancellationToken cancellationToken = default) =>
        _duties.GetDutiesAsync(viewer, cancellationToken);
}

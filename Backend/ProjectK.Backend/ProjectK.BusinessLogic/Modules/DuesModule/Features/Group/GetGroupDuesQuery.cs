using ProjectK.BusinessLogic.Modules.DuesModule.Features;
using ProjectK.BusinessLogic.Modules.DuesModule.Models;
using ProjectK.BusinessLogic.Modules.DuesModule.Rules;
using ProjectK.BusinessLogic.Modules.DuesModule.Services;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Dtos.DuesModule;
using ProjectK.Common.Entities.DuesModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Models.DuesModule;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Features.Group;

public sealed record GetGroupDuesQuery(Guid GroupKey) : IRequest<ServiceResult<GroupDuesDto>>;

/// <summary>
/// A гурток's whole box in one read. Charges are brought up to date first, so a quarter that began
/// since the last visit is already on the table.
/// </summary>
internal sealed class GetGroupDuesQueryHandler(
    DuesAccessService access,
    IUnitOfWork dues,
    IDuesChargeService accrual,
    IIdentityModule resourceAccess,
    TimeProvider time,
    IKraiModule krai,
    DuesAccountRowService rows,
    DuesReadService reads)
    : IRequestHandler<GetGroupDuesQuery, ServiceResult<GroupDuesDto>>
{
    private readonly IKraiModule _krai = krai;

    public async Task<ServiceResult<GroupDuesDto>> Handle(GetGroupDuesQuery request, CancellationToken cancellationToken)
    {
        var (group, failure) = await access.OpenGroupAsync<GroupDuesDto>(request.GroupKey, cancellationToken);
        if (group is null)
        {
            return failure!;
        }

        var kurinKey = group.KurinKey;
        await accrual.ChargeKurinAsync(kurinKey, cancellationToken);

        var kurinRates = await dues.KurinDuesRates.GetForKurinAsync(kurinKey, cancellationToken);
        var groupRates = await dues.GroupDuesRates.GetForKurinAsync(kurinKey, cancellationToken);
        var concessions = await dues.DuesConcessions.GetForKurinAsync(kurinKey, cancellationToken);
        var charges = await dues.DuesCharges.GetForKurinAsync(kurinKey, cancellationToken);
        var entries = await dues.DuesEntries.GetForKurinAsync(kurinKey, cancellationToken);
        var grants = await dues.DuesConcessionGrants.GetForKurinAsync(kurinKey, cancellationToken);
        var names = await reads.NamesAsync(kurinKey, cancellationToken);

        var ledger = new KurinDuesModel(kurinRates, groupRates, concessions, charges, entries, grants);
        var accounts = ledger.Accounts();
        var krai = (await _krai.GetForKurinAsync(kurinKey, cancellationToken)).ToDuesKrai();
        var current = krai.QuarterOf(time.GetUtcNow());

        var tags = await rows.TagsAsync(kurinKey, cancellationToken);
        var accountDtos = DuesAccountRowService.Map(accounts, group.GroupKey, ledger, names, grants, current, tags);

        var entryDtos = entries
            .Where(e => e.GroupKey == group.GroupKey)
            .OrderByDescending(e => e.OccurredOn)
            .ThenByDescending(e => e.CreatedDate)
            .Select(names.ToDto)
            .ToList();

        var box = ledger.GroupCashBox(group.GroupKey, accounts);
        var handover = ledger.KurinCashBox(accounts).Handovers.FirstOrDefault(h => h.GroupKey == group.GroupKey)
            ?? new GroupHandoverModel(group.GroupKey, 0, 0, 0);

        var canKeep = await resourceAccess.CheckAccessAsync(ResourceType.GroupDues, ResourceAction.Create, group.GroupKey, cancellationToken);
        var canVerify = await resourceAccess.CheckAccessAsync(ResourceType.GroupDues, ResourceAction.Manage, group.GroupKey, cancellationToken);
        var canSetKurinRates = await resourceAccess.CheckAccessAsync(ResourceType.KurinDues, ResourceAction.Update, kurinKey, cancellationToken);

        return new ServiceResult<GroupDuesDto>(ResultType.Success, new GroupDuesDto
        {
            GroupKey = group.GroupKey,
            KurinKey = kurinKey,
            GroupName = group.Name,
            Currency = krai.Currency,
            NumberLocale = krai.NumberLocale,
            Upstream = krai.Dues.Upstream,
            KraiConcessions = krai.Dues.Concessions.Select(r => r.ToDto()).ToList(),
            CurrentQuarter = current.ToDto(),
            Years = Years(charges, current),
            KurinRates = kurinRates.Select(r => r.ToDto()).ToList(),
            GroupRates = groupRates.Where(r => r.GroupKey == group.GroupKey).Select(r => new GroupDuesRateDto
            {
                FromQuarter = DuesQuarterModel.FromIndex(r.FromQuarter).ToDto(),
                GroupShare = r.GroupShare
            }).ToList(),
            Accounts = accountDtos,
            Tags = tags.All,
            Entries = entryDtos,
            Box = new CashBoxDto
            {
                Cash = box.Box.Cash,
                Card = box.Box.Card,
                Total = box.Box.Total,
                ToForward = box.Box.ToForward,
                // Never reported for a гурток's box; only the kurin's shows it.
                Ahead = 0,
                Own = box.Box.Own,
                InTransit = box.InTransit
            },
            Handover = new DuesHandoverDto
            {
                OwedUp = handover.OwedUp,
                Transferred = handover.Transferred,
                Received = handover.Received,
                Outstanding = handover.Outstanding
            },
            People = names.Members,
            Viewer = new DuesViewerDto { CanKeep = canKeep.IsAllowed, CanVerify = canVerify.IsAllowed, CanSetKurinRates = canSetKurinRates.IsAllowed }
        });
    }

    /// <summary>Every пластовий рік from the first charge to today, newest first.</summary>
    private static IReadOnlyList<PlastYearDto> Years(IReadOnlyList<DuesCharge> charges, DuesQuarterModel current) =>
        DuesMapping.Years(charges.Count == 0 ? current : DuesQuarterModel.FromIndex(charges.Min(c => c.Quarter)), current);
}

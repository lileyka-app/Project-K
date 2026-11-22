using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Models.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;

/// <summary>«Справи» from вмілості: those handed in by the youths whose progress the viewer may confirm.</summary>
public sealed class BadgeDutyReader : IDutySource
{
    private readonly IMembershipDirectory _memberships;
    private readonly IMemberProgressDirectory _progress;

    public BadgeDutyReader(IMembershipDirectory memberships, IMemberProgressDirectory progress)
    {
        _memberships = memberships;
        _progress = progress;
    }

    public async Task<IReadOnlyList<PendingDutyModel>> GetDutiesAsync(DutyViewerModel viewer, CancellationToken cancellationToken = default)
    {
        var rights = viewer.Rights;
        if (!rights.ForAnyGroup(ResourceType.BadgeProgress, ResourceAction.Update))
        {
            return [];
        }

        var people = (await _memberships.GetPeopleInKurinAsync(viewer.KurinKey, cancellationToken))
            .Where(p => rights.ForGroup(ResourceType.BadgeProgress, ResourceAction.Update, p.GroupKey))
            .Select(p => p.MemberKey)
            .ToList();
        var count = await _progress.CountSubmittedBadgesAsync(people, cancellationToken);
        return count > 0 ? [new PendingDutyModel(MyDutyKind.BadgesToReview, count)] : [];
    }
}

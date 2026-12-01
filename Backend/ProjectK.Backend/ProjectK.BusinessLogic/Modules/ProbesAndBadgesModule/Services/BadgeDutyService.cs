using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Models.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;

/// <summary>«Справи» from вмілості: those handed in by the youths whose progress the viewer may confirm.</summary>
internal sealed class BadgeDutyService(IKurinModule memberships, MemberProgressService progress)
{
    public async Task<IReadOnlyList<PendingDutyModel>> GetDutiesAsync(DutyViewerModel viewer, CancellationToken cancellationToken = default)
    {
        var rights = viewer.Rights;
        if (!rights.ForAnyGroup(ResourceType.BadgeProgress, ResourceAction.Update))
        {
            return [];
        }

        var people = (await memberships.GetMembersInKurinAsync(viewer.KurinKey, cancellationToken))
            .Where(p => rights.ForGroup(ResourceType.BadgeProgress, ResourceAction.Update, p.GroupKey))
            .Select(p => p.MemberKey)
            .ToList();
        var count = await progress.CountSubmittedBadgesAsync(people, cancellationToken);
        return count > 0 ? [new PendingDutyModel(MyDutyKind.BadgesToReview, count)] : [];
    }
}

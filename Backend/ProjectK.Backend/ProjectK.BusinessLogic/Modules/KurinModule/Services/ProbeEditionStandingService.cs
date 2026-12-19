using ProjectK.BusinessLogic.Modules.KurinModule.Rules;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Models.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Services;

/// <summary>
/// The probe edition of some of a kurin's гуртки, with where each youth stands in it and whether the
/// viewer may switch the гурток. Read for the kurin's settings (every гурток) and for one гурток's page.
/// </summary>
internal sealed class ProbeEditionStandingService(
    IProbesCatalogService catalog,
    IProbesAndBadgesModule progress,
    IMemberModule memberModule,
    IIdentityModule access,
    IMembershipService memberships)
{
    /// <summary>The editions the catalogue offers the kurin's край, and <paramref name="groups"/> in name order.</summary>
    public async Task<KurinProbeEditionsDto> ReadAsync(Kurin kurin, IEnumerable<Group> groups, CancellationToken cancellationToken)
    {
        var editions = OfferedProbeEditionRules.OfferedTo(catalog, kurin.KraiCode);
        var ordered = groups.OrderBy(group => group.Name, StringComparer.CurrentCulture).ToList();
        var shown = ordered.Select(group => group.GroupKey).ToHashSet();

        var youthByGroup = (await memberships.GetInKurinAsync(kurin.KurinKey, cancellationToken))
            .Where(membership => membership.LeftAtUtc is null && membership.Kind == MembershipKind.Youth
                && membership.GroupKey is { } groupKey && shown.Contains(groupKey))
            .GroupBy(membership => membership.GroupKey!.Value)
            .ToDictionary(group => group.Key, group => group.Select(membership => membership.MemberKey).Distinct().ToList());
        var everyone = youthByGroup.Values.SelectMany(keys => keys).Distinct().ToList();
        var placed = await progress.GetMemberProbeEditionsAsync(everyone, cancellationToken);
        var names = everyone.Count == 0
            ? new Dictionary<Guid, string>()
            : (await memberModule.GetByKeysAsync(everyone, cancellationToken)).ToDictionary(member => member.MemberKey, member => member.FullName);

        var rows = new List<GroupProbeEditionDto>();
        foreach (var group in ordered)
        {
            var canChange = (await access.CheckAccessAsync(
                ResourceType.GroupProbeEdition, ResourceAction.Update, group.GroupKey, cancellationToken)).IsAllowed;
            var members = youthByGroup.GetValueOrDefault(group.GroupKey, [])
                .Select(memberKey => Standing(memberKey, names.GetValueOrDefault(memberKey, string.Empty), placed.GetValueOrDefault(memberKey)))
                .OrderBy(member => member.FullName, StringComparer.CurrentCulture)
                .ToList();
            rows.Add(new GroupProbeEditionDto(group.GroupKey, group.Name, OfferedProbeEditionRules.Effective(editions, group.ProbeEdition), canChange, members));
        }

        return new KurinProbeEditionsDto(editions, rows);
    }

    private static GroupMemberStandingDto Standing(Guid memberKey, string fullName, MemberProbeEditionModel? placed) =>
        placed is null
            ? new GroupMemberStandingDto(memberKey, fullName, HasStarted: false, Edition: null, ProbeTitle: null, IsHeld: false)
            : new GroupMemberStandingDto(memberKey, fullName, HasStarted: true, placed.Edition, placed.ProbeTitle, placed.IsBound);
}

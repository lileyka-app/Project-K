using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule;

/// <summary>The door of проби й вмілості: forwards to the module's progress, catalogue and duty services.</summary>
internal sealed class ProbesAndBadgesModule(
    MemberProgressService progress,
    IProbeCatalogService probes,
    IBadgeCatalogService badges,
    MemberProbeSequenceService lines,
    BadgeDutyService duties)
    : IProbesAndBadgesModule
{
    public Task<MemberProgressDto> GetForMemberAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        progress.GetForMemberAsync(memberKey, cancellationToken);

    public Task<int> CountSubmittedBadgesAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default) =>
        progress.CountSubmittedBadgesAsync(memberKeys, cancellationToken);

    public Task<IReadOnlyCollection<string>> GetSignedPointIdsAsync(Guid memberKey, string probeId, CancellationToken cancellationToken = default) =>
        progress.GetSignedPointIdsAsync(memberKey, probeId, cancellationToken);

    public Task<int> CountForMemberAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        progress.CountForMemberAsync(memberKey, cancellationToken);

    public Task<KurinProgressFactsModel> GetFactsForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        progress.GetFactsForKurinAsync(kurinKey, cancellationToken);

    public Task<IReadOnlyDictionary<Guid, MemberProgressDetailModel>> GetDetailsForMembersAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default) =>
        progress.GetDetailsForMembersAsync(memberKeys, cancellationToken);

    public IReadOnlyList<ProbeSummaryDto> GetProbeSummaries() => probes.GetProbeSummaries();

    public GroupedProbeDto? GetGroupedProbeById(string probeId) => probes.GetGroupedProbeById(probeId);

    public BadgesMetadataDto GetBadgesMetadata() => badges.GetBadgesMetadata();

    public IReadOnlyList<BadgeDto> GetBadges(int take) => badges.GetBadges(take);

    public BadgeDto? GetBadgeById(string id) => badges.GetBadgeById(id);

    public Task<IReadOnlyDictionary<Guid, MemberProbeEditionModel>> GetMemberProbeEditionsAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default) =>
        lines.GetMemberProbeEditionsAsync(memberKeys, cancellationToken);

    public IReadOnlyList<CatalogProbeModel> GetCatalogProbes() => probes.GetCatalogProbes();

    public IReadOnlyList<string> GetBadgeIds() => probes.GetBadgeIds();

    public string GetBadgeTitle(string badgeId) => probes.GetBadgeTitle(badgeId);

    public Task<IReadOnlyList<PendingDutyModel>> GetDutiesAsync(DutyViewerModel viewer, CancellationToken cancellationToken = default) =>
        duties.GetDutiesAsync(viewer, cancellationToken);
}

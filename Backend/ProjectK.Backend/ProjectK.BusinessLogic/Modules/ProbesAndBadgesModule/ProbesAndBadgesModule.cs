using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule;

/// <summary>The door of проби й вмілості: forwards to the module's progress, catalogue and duty services.</summary>
/// <remarks>
/// Also registered as an <see cref="IDutySource"/>: «Справи» still collect every source, until they
/// ask each module's door instead (ARCH phase 7).
/// </remarks>
internal sealed class ProbesAndBadgesModule : IProbesAndBadgesModule, IDutySource
{
    private readonly MemberProgressService _progress;
    private readonly IProbeCatalogService _probes;
    private readonly IBadgeCatalogService _badges;
    private readonly MemberProbeLineService _lines;
    private readonly ProgressCatalogService _catalog;
    private readonly BadgeDutyService _duties;

    public ProbesAndBadgesModule(
        MemberProgressService progress,
        IProbeCatalogService probes,
        IBadgeCatalogService badges,
        MemberProbeLineService lines,
        ProgressCatalogService catalog,
        BadgeDutyService duties)
    {
        _progress = progress;
        _probes = probes;
        _badges = badges;
        _lines = lines;
        _catalog = catalog;
        _duties = duties;
    }

    public Task<MemberProgressDto> GetForMemberAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        _progress.GetForMemberAsync(memberKey, cancellationToken);

    public Task<int> CountSubmittedBadgesAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default) =>
        _progress.CountSubmittedBadgesAsync(memberKeys, cancellationToken);

    public Task<IReadOnlyCollection<string>> GetSignedPointIdsAsync(Guid memberKey, string probeId, CancellationToken cancellationToken = default) =>
        _progress.GetSignedPointIdsAsync(memberKey, probeId, cancellationToken);

    public Task<int> CountForMemberAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        _progress.CountForMemberAsync(memberKey, cancellationToken);

    public Task<KurinProgressFactsModel> GetFactsForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        _progress.GetFactsForKurinAsync(kurinKey, cancellationToken);

    public Task<IReadOnlyDictionary<Guid, MemberProgressDetailModel>> GetDetailsForMembersAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default) =>
        _progress.GetDetailsForMembersAsync(memberKeys, cancellationToken);

    public IReadOnlyList<ProbeSummaryDto> GetProbeSummaries() => _probes.GetProbeSummaries();

    public GroupedProbeDto? GetGroupedProbeById(string probeId) => _probes.GetGroupedProbeById(probeId);

    public BadgesMetadataDto GetBadgesMetadata() => _badges.GetBadgesMetadata();

    public IReadOnlyList<BadgeDto> GetBadges(int take) => _badges.GetBadges(take);

    public BadgeDto? GetBadgeById(string id) => _badges.GetBadgeById(id);

    public Task<IReadOnlyDictionary<Guid, ProbeEditionHoldModel>> GetEditionHoldsAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default) =>
        _lines.GetEditionHoldsAsync(memberKeys, cancellationToken);

    public IReadOnlyList<CatalogProbeModel> GetCatalogProbes() => _catalog.GetCatalogProbes();

    public IReadOnlyList<string> GetBadgeIds() => _catalog.GetBadgeIds();

    public string GetBadgeTitle(string badgeId) => _catalog.GetBadgeTitle(badgeId);

    public Task<IReadOnlyList<PendingDutyModel>> GetDutiesAsync(DutyViewerModel viewer, CancellationToken cancellationToken = default) =>
        _duties.GetDutiesAsync(viewer, cancellationToken);
}

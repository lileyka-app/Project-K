using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.ProbesAndBadgesModule;

namespace ProjectK.Common.Contracts.ProbesAndBadgesModule;

/// <summary>
/// The door of проби й вмілості: what the module tells others about a person and its catalogue. It is the
/// whole of the way in: nobody outside reads <c>ProbeProgress</c> or <c>BadgeProgress</c> for someone else's sake.
/// <para>
/// The member's dossier is composed through this rather than joined to it. A join would read another
/// module's tables in the same query and could never be answered over a network; a call can.
/// </para>
/// </summary>
public interface IProbesAndBadgesModule
{
    /// <summary>Everything one person has taken and earned, in one call.</summary>
    Task<MemberProgressDto> GetForMemberAsync(Guid memberKey, CancellationToken cancellationToken = default);

    /// <summary>How many вмілості of these people are handed in and waiting to be confirmed.</summary>
    Task<int> CountSubmittedBadgesAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default);

    /// <summary>The ids of the points of one проба the person has had signed; empty when none.</summary>
    Task<IReadOnlyCollection<string>> GetSignedPointIdsAsync(Guid memberKey, string probeId, CancellationToken cancellationToken = default);

    /// <summary>
    /// How much there is, without reading it. The dossier index says what a folder holds before
    /// anyone asks to open it.
    /// </summary>
    Task<int> CountForMemberAsync(Guid memberKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Everything earned in one kurin that is worth points: вмілості confirmed, points of проби
    /// signed, проби verified — each with its day. One call for the whole kurin.
    /// </summary>
    Task<KurinProgressFactsModel> GetFactsForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// What the звіт куреня prints for each of these people, keyed by member. One call for the
    /// whole roster: the report used to read the progress tables itself, which was the last place
    /// outside this module to do so.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, MemberProgressDetailModel>> GetDetailsForMembersAsync(
        IReadOnlyCollection<Guid> memberKeys,
        CancellationToken cancellationToken = default);
    /// <summary>Every probe of the catalogue the API shows, in catalogue order.</summary>
    IReadOnlyList<ProbeSummaryDto> GetProbeSummaries();

    /// <summary>One probe with its points in sections; null when the catalogue has no such probe.</summary>
    GroupedProbeDto? GetGroupedProbeById(string probeId);

    /// <summary>What the вмілості catalogue says about itself.</summary>
    BadgesMetadataDto GetBadgesMetadata();

    /// <summary>The first <paramref name="take"/> вмілості of the catalogue.</summary>
    IReadOnlyList<BadgeDto> GetBadges(int take);

    /// <summary>One вмілість; null when the catalogue has no such one.</summary>
    BadgeDto? GetBadgeById(string id);

    /// <summary>
    /// Where some people stand in the editions of the probe programme: who is held to one whatever their
    /// гурток chooses (they closed a probe past the first place in it), and who only has a probe under
    /// way. Only people with a probe closed or under way; someone with nothing started is absent.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, MemberProbeEditionModel>> GetMemberProbeEditionsAsync(
        IReadOnlyCollection<Guid> memberKeys,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Every probe with its point ids, in catalogue order: the catalogue's shape for whoever must write
    /// progress from outside the module (the demo seeder), identifiers and titles only.
    /// </summary>
    IReadOnlyList<CatalogProbeModel> GetCatalogProbes();

    /// <summary>Every вмілість id, in catalogue order.</summary>
    IReadOnlyList<string> GetBadgeIds();

    /// <summary>The вмілість's title, as the journal labels it; the id when the catalogue does not know it.</summary>
    string GetBadgeTitle(string badgeId);

    /// <summary>вмілості in the viewer's kurin waiting for them to confirm; empty when nothing is theirs to do.</summary>
    Task<IReadOnlyList<PendingDutyModel>> GetDutiesAsync(DutyViewerModel viewer, CancellationToken cancellationToken = default);
}

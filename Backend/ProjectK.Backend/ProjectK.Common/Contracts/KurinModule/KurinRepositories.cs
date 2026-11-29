using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Entities.KurinModule.Planning;
using ProjectK.Common.Entities.KurinModule.Tags;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Models.KurinModule;

namespace ProjectK.Common.Contracts.KurinModule;

public interface IGroupRepository : IBaseEntityRepository<Group>
{
    Task<IEnumerable<Group>> GetAllAsync(Guid kurinKey, CancellationToken token = default);

    /// <summary>The гуртки with these keys, dissolved ones included, untracked.</summary>
    Task<IReadOnlyList<Group>> GetByKeysIncludingDissolvedAsync(IReadOnlyCollection<Guid> groupKeys, CancellationToken cancellationToken = default);
}

public interface IKurinCardSharingRepository : IBaseEntityRepository<KurinCardSharing>
{
    Task<KurinCardSharing?> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>The rows of these kurins; a kurin without one is absent.</summary>
    Task<IReadOnlyCollection<KurinCardSharing>> GetForKurinsAsync(IReadOnlyCollection<Guid> kurinKeys, CancellationToken cancellationToken = default);
}

/// <summary>
/// The report's read side. Splitting it out is what let the report itself move out of the API
/// project: the queries are eager-loaded and report-shaped, so they belong with the database, while
/// the assembly needs the probe and badge catalogues, which live in the business layer.
/// </summary>
public interface IKurinReportRepository
{
    /// <summary>
    /// Loads the kurin and everyone in it, or <c>null</c> when the kurin does not exist.
    /// <paramref name="currentUserKey"/> is included in the account lookup so the report can name
    /// whoever asked for it.
    /// </summary>
    Task<KurinReportSourceDataModel?> LoadAsync(
        Guid kurinKey,
        Guid? currentUserKey,
        CancellationToken cancellationToken = default);
}

public interface IKurinRepository : IListableRepository<Kurin>
{
    /// <summary>
    /// A kurin number is unique within its край and гілка only, so a lookup by number names both;
    /// without a гілка it is УПЮ, where every number lived before the older гілки came.
    /// </summary>
    Task<Kurin?> GetByNumberAsync(string kraiCode, int number, CancellationToken token = default, Ulad branch = Ulad.UPYu);

    /// <summary>Whether a УПЮ kurin of this край has the number.</summary>
    Task<bool> ExistsAsync(string kraiCode, int number, CancellationToken token = default);

    /// <summary>
    /// Whether another kurin of the край already holds the number in this гілка, in any of its гілки
    /// rather than only its main one. <paramref name="exceptKurinKey"/> leaves out the kurin asking.
    /// </summary>
    Task<bool> IsNumberTakenAsync(string kraiCode, Ulad branch, int number, Guid? exceptKurinKey = null, CancellationToken token = default);

    /// <summary>The kurins of one край, by number; підготовчі last.</summary>
    Task<IReadOnlyList<Kurin>> GetInKraiAsync(string kraiCode, CancellationToken token = default);
}

public interface IKurinTagRepository : IBaseEntityRepository<KurinTag>
{
    /// <summary>The kurin's tags, by name, untracked.</summary>
    Task<IReadOnlyList<KurinTag>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>A tag with everyone who carries it, tracked, for changing who carries it or deleting it.</summary>
    Task<KurinTag?> GetWithMembersAsync(Guid kurinTagKey, CancellationToken cancellationToken = default);

    /// <summary>Whether another tag of the kurin already has this name, ignoring case.</summary>
    Task<bool> NameTakenAsync(Guid kurinKey, string name, Guid? exceptKurinTagKey, CancellationToken cancellationToken = default);

    /// <summary>Every tag on every person in the kurin now, in one read.</summary>
    Task<IReadOnlyList<MemberTag>> GetAssignmentsAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>The kurin's tags on these people, in one read.</summary>
    Task<IReadOnlyList<MemberTag>> GetAssignmentsAsync(
        Guid kurinKey,
        IReadOnlyCollection<Guid> memberKeys,
        CancellationToken cancellationToken = default);

    /// <summary>The kurin's tags on one person, tracked, for changing them.</summary>
    Task<IReadOnlyList<MemberTag>> GetTrackedForMemberAsync(Guid kurinKey, Guid memberKey, CancellationToken cancellationToken = default);

    /// <summary>How many of the kurin's tags each of these people carries now.</summary>
    Task<IReadOnlyDictionary<Guid, int>> CountPerMemberAsync(
        Guid kurinKey,
        IReadOnlyCollection<Guid> memberKeys,
        CancellationToken cancellationToken = default);

    /// <summary>Everyone carrying the tag who is in the kurin now.</summary>
    Task<IReadOnlyList<Guid>> GetMemberKeysAsync(Guid kurinTagKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Holds these people's tags for the rest of the current transaction: a second change to the tags of
    /// any of them waits until this one commits, so a count read after it is the count that stands.
    /// </summary>
    Task HoldMembersAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default);

    void AddAssignment(MemberTag assignment);
    void RemoveAssignment(MemberTag assignment);

    /// <summary>The kurin's switches, tracked; null when the kurin keeps the defaults.</summary>
    Task<KurinTagSettings?> GetSettingsAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    void AddSettings(KurinTagSettings settings);
}

public interface IPlanningSessionRepository : IBaseEntityRepository<PlanningSession>
{
    Task<PlanningSession?> GetByKeyWithDetailsAsync(Guid entityKey, CancellationToken cancellationToken = default);
    Task<IEnumerable<PlanningSession>> GetAllByKurinKeyAsync(Guid kurinKey, CancellationToken cancellationToken = default);
}

public interface IUladChangeRepository : IBaseEntityRepository<UladChange>
{
    /// <summary>The request a kurin is waiting on, if it has one: a kurin keeps at most one open.</summary>
    Task<UladChange?> GetPendingForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Settles the request only if it is still waiting, in one statement, so a parallel approve and
    /// reject cannot both go through. False when someone settled it first. Run it inside the
    /// transaction that applies the decision, so a later failure takes the settlement back too.
    /// </summary>
    Task<bool> TrySettleAsync(Guid requestKey, UladChangeStatus status, Guid? reviewedByUserKey, DateTime reviewedAtUtc, CancellationToken cancellationToken = default);

    /// <summary>
    /// The administrators' inbox, newest first: every request still waiting and the latest
    /// <paramref name="settledShown"/> settled ones, so the list does not grow with the history.
    /// </summary>
    Task<IReadOnlyList<UladChange>> GetInboxAsync(int settledShown, CancellationToken cancellationToken = default);
}

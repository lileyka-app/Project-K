using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.KurinModule;

namespace ProjectK.Common.Contracts.KurinModule;

public interface ILeadershipRepository
{
    Task<Leadership?> GetByKeyAsync(Guid leadershipKey, CancellationToken cancellationToken = default);
    Task<IEnumerable<Leadership>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<Leadership>> GetAllByTypeAsync(LeadershipType type, Guid entityKey, CancellationToken cancellationToken = default);

    void Add(Leadership leadership, CancellationToken cancellationToken = default);
    void Update(Leadership leadership, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks the office record a гурток carries for deletion and reports its keys; the history
    /// cascades in the database.
    /// <para>
    /// Needed because <c>Leadership.GroupKey</c> is <c>Restrict</c>: a гурток that still carries a
    /// провід cannot be deleted, and the database refuses it rather than cascading. The keys come
    /// back so the caller can clear what still points at those offices.
    /// </para>
    /// </summary>
    Task<IReadOnlyList<Guid>> DeleteForGroupAsync(Guid groupKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ends the провід of a гурток being dissolved and everyone still seated in it, on
    /// <paramref name="on"/>. The records stay for the archive. Reports the office keys.
    /// </summary>
    Task<IReadOnlyList<Guid>> CloseForGroupAsync(Guid groupKey, DateOnly on, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ends every role a person still holds in one kurin — its own провід and its гуртки' — on
    /// <paramref name="on"/>, and reports them with their провід. Someone who leaves a kurin takes no
    /// role of it along, and one who comes back is given roles anew.
    /// </summary>
    Task<IReadOnlyList<Office>> CloseForMemberInKurinAsync(Guid memberKey, Guid kurinKey, DateOnly on, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks every office in a kurin for deletion — its own and its гуртки's — and reports the keys.
    /// <para>
    /// Both <c>Leadership.KurinKey</c> and <c>Leadership.GroupKey</c> are <c>NO ACTION</c>. Гуртки cascade
    /// with the kurin, but that cascade is itself refused while an office still points at one, so
    /// the гурток offices have to go too.
    /// </para>
    /// </summary>
    Task<IReadOnlyList<Guid>> DeleteForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    Task<IEnumerable<Office>> GetOfficesAsync(Guid leadershipKey, CancellationToken cancellationToken = default);
    /// <summary>Every office a person has held, anywhere, each with its провід; untracked.</summary>
    Task<IReadOnlyList<Office>> GetHistoriesForMemberAsync(Guid memberKey, CancellationToken cancellationToken = default);

    void OfficesRemoveRange(IEnumerable<Office> histories);

    /// <summary>The offices a member currently holds (active <see cref="Office"/>), each with its провід.</summary>
    Task<IReadOnlyList<OfficeModel>> GetActiveOfficesForMemberAsync(Guid memberKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// The offices an account currently holds <b>inside one kurin</b> — the question access
    /// control actually asks. An office of another kurin does not appear, and neither does one
    /// held under a membership that has ended.
    /// <para>
    /// It starts from <c>Memberships</c> and never touches the member table: who someone is has
    /// no bearing on what they may do, and this read is the place that would quietly reintroduce
    /// the dependency.
    /// </para>
    /// Only the seats: a mentor assignment, which also counts as an office, is folded in by the
    /// kurin module (<c>MentorOfficeRules</c>), which answers through <see cref="IKurinModule"/>.
    /// </summary>
    Task<IReadOnlyList<OfficeModel>> GetActiveOfficesForAccountInKurinAsync(
        Guid userKey,
        Guid kurinKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Member keys holding an active office in one of <paramref name="roles"/>, optionally scoped to a
    /// kurin (курінний/КВ offices) or a specific group (гуртковий offices).
    /// </summary>
    Task<IReadOnlyList<Guid>> GetActiveOfficeMemberKeysAsync(
        IReadOnlyCollection<OfficeRole> roles,
        Guid? kurinKey = null,
        Guid? groupKey = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Members seated in a kurin- or КВ-scoped office of the kurin, one row per seat, each with its
    /// office. A виховник closed over a гурток but never seated is not among them; the КВ as the
    /// screen shows it adds those through <c>MentorOfficeRules.KvWithMentors</c>.
    /// </summary>
    Task<IReadOnlyList<MemberLookupRowModel>> GetOfficeHoldersAsync(
        Guid kurinKey,
        LeadershipType type,
        CancellationToken cancellationToken = default);

    /// <summary>Every провід/КВ that belongs to the kurin (курінь/КВ by kurin, гуртковий by its group).</summary>
    Task<IReadOnlyList<LeadershipRefModel>> GetLeadershipRefsForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>User keys of the members who currently hold an office in the given провід (active history).</summary>
    Task<IReadOnlyList<Guid>> GetActiveMemberUserKeysForLeadershipAsync(Guid leadershipKey, CancellationToken cancellationToken = default);

    /// <summary>Member keys of those who currently hold an office in the given провід.</summary>
    Task<IReadOnlyList<Guid>> GetActiveMemberKeysForLeadershipAsync(Guid leadershipKey, CancellationToken cancellationToken = default);

    /// <summary>The провід keys a member currently belongs to (active <see cref="Office"/>).</summary>
    Task<IReadOnlyList<Guid>> GetActiveLeadershipKeysForMemberAsync(Guid memberKey, CancellationToken cancellationToken = default);
}

public interface IMentorAssignmentRepository : IBaseEntityRepository<MentorAssignment>
{
    Task<IEnumerable<MentorAssignment>> GetByMentorUserKeyAsync(Guid mentorUserKey, CancellationToken cancellationToken = default);
    Task<IEnumerable<MentorAssignment>> GetByGroupKeyAsync(Guid groupKey, CancellationToken cancellationToken = default);
    Task<IEnumerable<MentorAssignment>> GetByKurinKeyAsync(Guid kurinKey, CancellationToken cancellationToken = default);
    /// <summary>
    /// The assignment of one mentor to one group. A pair can hold several rows, because revoking
    /// keeps the old one as history: the active assignment wins, otherwise the latest revoked one.
    /// </summary>
    Task<MentorAssignment?> GetSpecificAssignmentAsync(Guid mentorUserKey, Guid groupKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// The гуртки this account runs as виховник in one kurin right now, by name. Revoked
    /// assignments are history and do not count.
    /// </summary>
    Task<IReadOnlyList<GroupRefDto>> GetActiveGroupsAsync(Guid mentorUserKey, Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>Whether this account runs any гурток of the kurin as виховник right now.</summary>
    Task<bool> HasActiveInKurinAsync(Guid mentorUserKey, Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// The people who run a гурток of the kurin as виховник right now, once each and without an
    /// office: whether the assignment counts as one is <c>MentorOfficeRules</c>' to say.
    /// </summary>
    Task<IReadOnlyList<MemberLookupRowModel>> GetActiveMentorsInKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);
}

using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.KurinModule;

namespace ProjectK.Common.Contracts.IdentityModule;

public interface IAccountInvitationRepository : IBaseEntityRepository<AccountInvitation>
{
    Task<AccountInvitation?> GetByTokenAsync(string token, CancellationToken cancellationToken = default);
    Task<AccountInvitation?> GetActiveByWaitlistEntryKeyAsync(Guid waitlistEntryKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Every invitation that can still activate the given account, whichever queue entry it hangs
    /// off. A resend has to revoke all of them: an account that collected two live tokens over
    /// several resends must not keep one alive after being handed a third.
    /// </summary>
    Task<IReadOnlyList<AccountInvitation>> GetActiveForTargetUserAsync(Guid targetUserKey, CancellationToken cancellationToken = default);
}

/// <summary>
/// The account queries the business layer needs.
/// <para>
/// These used to be written as LINQ over <c>UserManager.Users</c>, which is an <c>IQueryable</c> —
/// so the handlers had to reference EF Core to await it, and the shape of the query lived in the
/// handler rather than behind the repository line like every other read.
/// </para>
/// </summary>
public interface IAppUserRepository
{
    Task<IReadOnlyList<AppUser>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// The account holding an address, or <c>null</c>. Used where an onboarding record has to be
    /// tied back to the account it belongs to and only the address is at hand.
    /// </summary>
    Task<AppUser?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>
    /// How many of these accounts finished onboarding. The caller names the accounts because who
    /// belongs to a kurin is a question for membership, and an account record cannot answer it:
    /// <c>AppUser.KurinKey</c> is written once when the account is opened and never again.
    /// </summary>
    Task<int> CountActiveAsync(
        IReadOnlyCollection<Guid> userKeys,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Forgets the kurin on every account that has stepped into it (<c>ActiveKurinKey</c>). The
    /// column now has a foreign key that sets it null when the kurin goes, but the accounts are
    /// still cleared here, in the same unit of work, so a reader in the same transaction never
    /// sees them scoped to a kurin that no longer exists. Tracked; lands with the caller's
    /// <c>SaveChangesAsync</c>.
    /// </summary>
    Task DetachFromKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// The kurin the account last stepped into (<c>ActiveKurinKey</c>), or <c>null</c> when it never
    /// chose or does not exist. A push that opens a kurin's screen checks it is the kurin the app is in.
    /// </summary>
    Task<Guid?> GetActiveKurinKeyAsync(Guid userKey, CancellationToken cancellationToken = default);
}

public interface IDismissedDutyRepository : IBaseEntityRepository<DismissedDuty>
{
    /// <summary>Every duty the account hid, untracked.</summary>
    Task<IReadOnlyList<DismissedDuty>> GetForUserAsync(Guid userKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// The account's hidden duties to change or remove, tracked: the one under <paramref name="dutyKey"/>,
    /// or all of them when it is null.
    /// </summary>
    Task<IReadOnlyList<DismissedDuty>> GetToChangeAsync(Guid userKey, string? dutyKey, CancellationToken cancellationToken = default);
}

/// <summary>
/// Reads only the keys an authorization decision needs. The entity repositories load a
/// full graph for editing; ResourceAuthorizeFilter runs on nearly every request, so it
/// gets its own projection instead.
/// </summary>
public interface IResourceScopeRepository
{
    /// <summary>
    /// The scope of a resource <b>as seen from</b> <paramref name="inKurinKey"/>. The caller's
    /// kurin is part of the question because a person can belong to several: their гурток, and
    /// whether they are reachable at all, is only meaningful within one of them. Null means the
    /// resource does not exist there, which is the same answer as it not existing.
    /// </summary>
    Task<ResourceScopeModel?> GetScopeAsync(
        ResourceType resourceType,
        Guid resourceKey,
        Guid inKurinKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The open memberships of the person a resource is about — a person, their data, their progress —
    /// one row per гілка of each kurin; empty for anything else. Whether they make the person a
    /// senior is <c>SeniorStandingRules</c>' to say.
    /// </summary>
    Task<IReadOnlyList<MembershipUladRowModel>> GetOpenMembershipUladsAsync(
        ResourceType resourceType,
        Guid resourceKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The account of the person a resource is about — a person, their data, their progress — and
    /// null for anything else or a person without an account. Asked without a kurin: a person's
    /// own record is theirs whether or not they stand in any kurin today.
    /// </summary>
    Task<Guid?> GetMemberAccountKeyAsync(
        ResourceType resourceType,
        Guid resourceKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// What the user holds over гуртки in this kurin, each source apart: active гуртковий offices,
    /// mentor assignments in force and the group they are a member of. Which of them the "own groups"
    /// tier counts is <c>LedGroupRules</c>' to say.
    /// </summary>
    Task<LedGroupSourcesRowModel> GetLedGroupSourcesAsync(
        Guid userKey,
        Guid kurinKey,
        CancellationToken cancellationToken = default);
}

public interface ISystemSettingRepository : IListableRepository<SystemSetting>
{
    Task<SystemSetting?> GetByKeyAsync(string key, CancellationToken token = default);
}

public interface IUserTileLayoutRepository : IBaseEntityRepository<UserTileLayout>
{
    Task<IEnumerable<UserTileLayout>> GetByUserAsync(Guid userKey, CancellationToken cancellationToken = default);
    Task<UserTileLayout?> GetByBoardAsync(Guid userKey, string boardKey, CancellationToken cancellationToken = default);
}

public interface IWaitlistRepository : IListableRepository<WaitlistEntry>
{
    Task<WaitlistEntry?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
}

using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.MemberModule;
using ProjectK.Common.Models.Shared;

namespace ProjectK.Common.Contracts.IdentityModule;

/// <summary>
/// The identity module's door: accounts, sessions and the access engine every module asks before it
/// acts. Every other module holds this contract alone; the engine's services stay inside the module.
/// </summary>
public interface IIdentityModule
{
    Task<ResourceAccessDecisionModel> CheckAccessAsync(
        ResourceType resourceType,
        ResourceAction action,
        Guid resourceKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks <paramref name="resourceType"/> permission but reads the scope from a different entity.
    /// <para>
    /// Signing a probe point is a <c>ProbeProgress</c> permission, yet the route carries the member's
    /// key — the progress record may not exist yet. Without this the endpoints all borrowed
    /// <c>Member:Update</c>, which is how one permission came to cover thirteen operations.
    /// </para>
    /// </summary>
    Task<ResourceAccessDecisionModel> CheckAccessAsync(
        ResourceType resourceType,
        ResourceAction action,
        ResourceType scopeResourceType,
        Guid scopeResourceKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether the kurin's policy lets the caller exercise <paramref name="capability"/> on the
    /// resource: the reach it gives their audiences, checked against the resource's scope the same
    /// way a permission is. This is how a level is checked — a leveled capability shares its
    /// permission with the other levels, so the permission alone cannot tell them apart.
    /// </summary>
    Task<ResourceAccessDecisionModel> CheckCapabilityAsync(
        KurinCapability capability,
        ResourceType scopeResourceType,
        Guid scopeResourceKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The guard on a senior's youth record, for what one endpoint shares with other records: an
    /// УПЮ відзначення beside a senior one, ступені beside the rest of the profile. Allowed when the
    /// person stands in no УСП or УПС kurin. Otherwise only who holds the kurin-wide right in the kurin
    /// they stand in now, and the person themself only where <paramref name="ownerMayChange"/>.
    /// Probes, signed or not, nobody changes. Where the change is a capability the kurin sets level
    /// by level — confirming an award of one level — <paramref name="capability"/> names it, and its
    /// reach counts rather than the widest of the permission it shares.
    /// </summary>
    Task<ResourceAccessDecisionModel> CheckSeniorYouthRecordAsync(
        ResourceType resourceType,
        ResourceAction action,
        Guid memberKey,
        bool ownerMayChange = false,
        CancellationToken cancellationToken = default,
        KurinCapability? capability = null);

    /// <summary>
    /// Every capability the caller may exercise on the resource, worked out from one read of its
    /// scope. Empty when the resource is out of reach altogether.
    /// </summary>
    Task<IReadOnlySet<KurinCapability>> ReachableCapabilitiesAsync(
        ResourceType scopeResourceType,
        Guid scopeResourceKey,
        CancellationToken cancellationToken = default);

    /// <summary>Every permission the caller holds here.</summary>
    Task<IReadOnlyCollection<PermissionModel>> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>The widest scope at which the caller holds (resource, action), if any.</summary>
    Task<Scope?> WidestScopeAsync(ResourceType resource, ResourceAction action, CancellationToken cancellationToken = default);

    /// <summary>
    /// How far the kurin's policy lets the caller exercise <paramref name="capability"/>: the widest
    /// reach over the audiences their roles fold into. Leveled capabilities are asked one level at a time.
    /// </summary>
    Task<CapabilityScope> GetCapabilityScopeAsync(KurinCapability capability, CancellationToken cancellationToken = default);

    /// <summary>
    /// Groups the user leads in this kurin: active гуртковий offices, explicit mentor assignments
    /// (legacy) and the group they are a member of. This is the "own groups" scope tier.
    /// </summary>
    Task<IReadOnlyCollection<Guid>> GetLedGroupKeysAsync(
        Guid userKey,
        Guid kurinKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether the person a resource is about stands in a УСП or УПС kurin now and is no longer a
    /// юнак anywhere — no open юнацьке membership in an УПЮ kurin. False for a resource that is not
    /// about a person.
    /// </summary>
    Task<bool> StandsInSeniorKurinAsync(
        ResourceType resourceType,
        Guid resourceKey,
        CancellationToken cancellationToken = default);

    /// <summary>The kurin's policy; the defaults when it has set nothing or is not there.</summary>
    Task<KurinAccessPolicyModel> GetAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>Drops every cached policy, so a save is seen by the next request.</summary>
    void Invalidate();

    /// <summary>The caller's mask.</summary>
    Task<MemberFieldMaskModel> ForViewerAsync(CancellationToken cancellationToken = default);

    Task<ReauthenticationModel> VerifyAsync(Guid userKey, string? password, string? code, CancellationToken cancellationToken = default);

    /// <summary>The account's current security stamp; null when the account is gone.</summary>
    Task<string?> GetSecurityStampAsync(Guid userKey, CancellationToken cancellationToken = default);

    /// <summary>Whether an account can still be issued for this address, and what holds it if not.</summary>
    Task<AccountAvailability> CheckAvailabilityAsync(
        string email,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates the pending account and its invitation. Failure carries the identity store's own
    /// reason, so the caller can decide between reporting it and treating it as a broken invariant.
    /// </summary>
    Task<ServiceResult<AccountProvisioningModel>> ProvisionAsync(
        AccountProvisioningRequestModel request,
        CancellationToken cancellationToken = default);

    /// <summary>The account as it stands now, or <c>null</c> when there is none under this key.</summary>
    Task<AccountSnapshotModel?> FindAsync(
        Guid userKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Issues a fresh invitation for an account nobody has claimed yet, first moving the account to
    /// <paramref name="email"/> when it was opened for another address. Every invitation issued before
    /// is revoked, so a letter that went to a mistyped address stops working. Refuses with
    /// <c>Conflict</c> an account that is already active, or an address someone else holds.
    /// <para>
    /// A new address is persisted immediately; the invitation is only added to the unit of work.
    /// </para>
    /// </summary>
    Task<ServiceResult<AccountProvisioningModel>> ReissueAccountInvitationAsync(
        Guid userKey,
        string email,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Moves an account that is already in use to another address and ends every session it holds.
    /// This is an admin correcting a record, not the owner's own change, so no confirmation letter
    /// is involved. Persisted immediately.
    /// </summary>
    Task<ServiceResult<Guid>> ChangeEmailAsync(
        Guid userKey,
        string email,
        CancellationToken cancellationToken = default);

    /// <summary>One account's roles changed: an office, a mentor assignment, a membership, admin.</summary>
    void MarkUser(Guid userKey);

    /// <summary>Everyone in a kurin may now do something else: its «Права й видимість» was saved.</summary>
    void MarkKurin(Guid kurinKey);

    /// <summary>
    /// Whether a token minted at <paramref name="issuedAt"/> for this account and kurin predates a
    /// change marked for either.
    /// </summary>
    bool IsStale(Guid userKey, Guid? kurinKey, DateTimeOffset issuedAt);

    /// <summary>
    /// The name each account goes by — first and last name, or the e-mail when it has none — for the
    /// given accounts in one read; an account that does not exist is left out.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, string>> GetAccountNamesAsync(IReadOnlyCollection<Guid> userKeys, CancellationToken cancellationToken = default);

    /// <summary>Whether the system settings require every privileged account to sign in with MFA.</summary>
    Task<bool> IsPrivilegedMfaRequiredAsync(CancellationToken cancellationToken = default);
}

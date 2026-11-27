using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.MemberModule;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.IdentityModule;

/// <summary>The identity module's door: answers every face of <see cref="IIdentityModule"/> through the module's own services.</summary>
/// <remarks>
/// Each face is also registered on its own service, so a consumer that holds one face never reaches
/// the door, and the singleton <see cref="IAccessChangeStore"/> stays one; the door is the whole.
/// </remarks>
internal sealed class IdentityModule : IIdentityModule
{
    private readonly IAccessChangeStore _changes;
    private readonly IAccountProvisioningService _accounts;
    private readonly ICurrentPermissions _permissions;
    private readonly IKurinAccessPolicyReader _policies;
    private readonly IMemberFieldAccess _fields;
    private readonly IReauthentication _reauthentication;
    private readonly IResourceAccessService _access;
    private readonly IResourceScopeReader _scopes;
    private readonly AccountNameService _names;
    private readonly MfaEnforcementService _mfa;

    public IdentityModule(
        IAccessChangeStore changes,
        IAccountProvisioningService accounts,
        ICurrentPermissions permissions,
        IKurinAccessPolicyReader policies,
        IMemberFieldAccess fields,
        IReauthentication reauthentication,
        IResourceAccessService access,
        IResourceScopeReader scopes,
        AccountNameService names,
        MfaEnforcementService mfa)
    {
        _changes = changes;
        _accounts = accounts;
        _permissions = permissions;
        _policies = policies;
        _fields = fields;
        _reauthentication = reauthentication;
        _access = access;
        _scopes = scopes;
        _names = names;
        _mfa = mfa;
    }

    public Task<IReadOnlyDictionary<Guid, string>> GetAccountNamesAsync(IReadOnlyCollection<Guid> userKeys, CancellationToken cancellationToken = default) =>
        _names.GetNamesAsync(userKeys, cancellationToken);

    public Task<bool> IsPrivilegedMfaRequiredAsync(CancellationToken cancellationToken = default) =>
        _mfa.IsPrivilegedMfaRequiredAsync(cancellationToken);

    public void MarkUser(Guid userKey) =>
        _changes.MarkUser(userKey);

    public void MarkKurin(Guid kurinKey) =>
        _changes.MarkKurin(kurinKey);

    public bool IsStale(Guid userKey, Guid? kurinKey, DateTimeOffset issuedAt) =>
        _changes.IsStale(userKey, kurinKey, issuedAt);

    public Task<AccountAvailability> CheckAvailabilityAsync(string email, CancellationToken cancellationToken = default) =>
        _accounts.CheckAvailabilityAsync(email, cancellationToken);

    public Task<ServiceResult<AccountProvisioningModel>> ProvisionAsync(AccountProvisioningRequestModel request, CancellationToken cancellationToken = default) =>
        _accounts.ProvisionAsync(request, cancellationToken);

    public Task<AccountSnapshotModel?> FindAsync(Guid userKey, CancellationToken cancellationToken = default) =>
        _accounts.FindAsync(userKey, cancellationToken);

    public Task<ServiceResult<AccountProvisioningModel>> ReissueAccountInvitationAsync(Guid userKey, string email, CancellationToken cancellationToken = default) =>
        _accounts.ReissueAccountInvitationAsync(userKey, email, cancellationToken);

    public Task<ServiceResult<Guid>> ChangeEmailAsync(Guid userKey, string email, CancellationToken cancellationToken = default) =>
        _accounts.ChangeEmailAsync(userKey, email, cancellationToken);

    public Task<IReadOnlyCollection<PermissionModel>> GetAsync(CancellationToken cancellationToken = default) =>
        _permissions.GetAsync(cancellationToken);

    public Task<Scope?> WidestScopeAsync(ResourceType resource, ResourceAction action, CancellationToken cancellationToken = default) =>
        _permissions.WidestScopeAsync(resource, action, cancellationToken);

    public Task<CapabilityScope> GetCapabilityScopeAsync(KurinCapability capability, CancellationToken cancellationToken = default) =>
        _permissions.GetCapabilityScopeAsync(capability, cancellationToken);

    public Task<KurinAccessPolicyModel> GetAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        _policies.GetAsync(kurinKey, cancellationToken);

    public void Invalidate() =>
        _policies.Invalidate();

    public Task<MemberFieldMaskModel> ForViewerAsync(CancellationToken cancellationToken = default) =>
        _fields.ForViewerAsync(cancellationToken);

    public Task<ReauthenticationModel> VerifyAsync(Guid userKey, string? password, string? code, CancellationToken cancellationToken = default) =>
        _reauthentication.VerifyAsync(userKey, password, code, cancellationToken);

    public Task<string?> GetSecurityStampAsync(Guid userKey, CancellationToken cancellationToken = default) =>
        _reauthentication.GetSecurityStampAsync(userKey, cancellationToken);

    public Task<ResourceAccessDecisionModel> CheckAccessAsync(ResourceType resourceType, ResourceAction action, Guid resourceKey, CancellationToken cancellationToken = default) =>
        _access.CheckAccessAsync(resourceType, action, resourceKey, cancellationToken);

    public Task<ResourceAccessDecisionModel> CheckAccessAsync(ResourceType resourceType, ResourceAction action, ResourceType scopeResourceType, Guid scopeResourceKey, CancellationToken cancellationToken = default) =>
        _access.CheckAccessAsync(resourceType, action, scopeResourceType, scopeResourceKey, cancellationToken);

    public Task<ResourceAccessDecisionModel> CheckCapabilityAsync(KurinCapability capability, ResourceType scopeResourceType, Guid scopeResourceKey, CancellationToken cancellationToken = default) =>
        _access.CheckCapabilityAsync(capability, scopeResourceType, scopeResourceKey, cancellationToken);

    public Task<ResourceAccessDecisionModel> CheckSeniorYouthRecordAsync(ResourceType resourceType, ResourceAction action, Guid memberKey, bool ownerMayChange = false, CancellationToken cancellationToken = default, KurinCapability? capability = null) =>
        _access.CheckSeniorYouthRecordAsync(resourceType, action, memberKey, ownerMayChange, cancellationToken, capability);

    public Task<IReadOnlySet<KurinCapability>> ReachableCapabilitiesAsync(ResourceType scopeResourceType, Guid scopeResourceKey, CancellationToken cancellationToken = default) =>
        _access.ReachableCapabilitiesAsync(scopeResourceType, scopeResourceKey, cancellationToken);

    public Task<IReadOnlyCollection<Guid>> GetLedGroupKeysAsync(Guid userKey, Guid kurinKey, CancellationToken cancellationToken = default) =>
        _scopes.GetLedGroupKeysAsync(userKey, kurinKey, cancellationToken);

    public Task<bool> StandsInSeniorKurinAsync(ResourceType resourceType, Guid resourceKey, CancellationToken cancellationToken = default) =>
        _scopes.StandsInSeniorKurinAsync(resourceType, resourceKey, cancellationToken);
}

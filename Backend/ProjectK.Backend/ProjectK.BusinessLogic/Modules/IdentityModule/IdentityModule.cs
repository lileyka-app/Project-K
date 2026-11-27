using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.MemberModule;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.IdentityModule;

/// <summary>The identity module's door: answers every face of <see cref="IIdentityModule"/> through the module's own services.</summary>
/// <remarks>
/// Each service is resolved on first use: the kurin door asks this one about rights, and this one asks it
/// about offices, so building every service with the door would close a cycle.
/// </remarks>
internal sealed class IdentityModule : IIdentityModule
{
    private readonly Lazy<IAccessChangeService> _changes;
    private readonly Lazy<IAccountProvisioningService> _accounts;
    private readonly Lazy<ICurrentPermissionsService> _permissions;
    private readonly Lazy<IKurinAccessPolicyService> _policies;
    private readonly Lazy<IMemberFieldAccessService> _fields;
    private readonly Lazy<IReauthenticationService> _reauthentication;
    private readonly Lazy<IResourceAccessService> _access;
    private readonly Lazy<IResourceScopeReadService> _scopes;
    private readonly Lazy<AccountNameService> _names;
    private readonly Lazy<MfaEnforcementService> _mfa;

    public IdentityModule(
        Lazy<IAccessChangeService> changes,
        Lazy<IAccountProvisioningService> accounts,
        Lazy<ICurrentPermissionsService> permissions,
        Lazy<IKurinAccessPolicyService> policies,
        Lazy<IMemberFieldAccessService> fields,
        Lazy<IReauthenticationService> reauthentication,
        Lazy<IResourceAccessService> access,
        Lazy<IResourceScopeReadService> scopes,
        Lazy<AccountNameService> names,
        Lazy<MfaEnforcementService> mfa)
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
        _names.Value.GetNamesAsync(userKeys, cancellationToken);

    public Task<bool> IsPrivilegedMfaRequiredAsync(CancellationToken cancellationToken = default) =>
        _mfa.Value.IsPrivilegedMfaRequiredAsync(cancellationToken);

    public void MarkUser(Guid userKey) =>
        _changes.Value.MarkUser(userKey);

    public void MarkKurin(Guid kurinKey) =>
        _changes.Value.MarkKurin(kurinKey);

    public bool IsStale(Guid userKey, Guid? kurinKey, DateTimeOffset issuedAt) =>
        _changes.Value.IsStale(userKey, kurinKey, issuedAt);

    public Task<AccountAvailability> CheckAvailabilityAsync(string email, CancellationToken cancellationToken = default) =>
        _accounts.Value.CheckAvailabilityAsync(email, cancellationToken);

    public Task<ServiceResult<AccountProvisioningModel>> ProvisionAsync(AccountProvisioningRequestModel request, CancellationToken cancellationToken = default) =>
        _accounts.Value.ProvisionAsync(request, cancellationToken);

    public Task<AccountSnapshotModel?> FindAsync(Guid userKey, CancellationToken cancellationToken = default) =>
        _accounts.Value.FindAsync(userKey, cancellationToken);

    public Task<ServiceResult<AccountProvisioningModel>> ReissueAccountInvitationAsync(Guid userKey, string email, CancellationToken cancellationToken = default) =>
        _accounts.Value.ReissueAccountInvitationAsync(userKey, email, cancellationToken);

    public Task<ServiceResult<Guid>> ChangeEmailAsync(Guid userKey, string email, CancellationToken cancellationToken = default) =>
        _accounts.Value.ChangeEmailAsync(userKey, email, cancellationToken);

    public Task<IReadOnlyCollection<PermissionModel>> GetAsync(CancellationToken cancellationToken = default) =>
        _permissions.Value.GetAsync(cancellationToken);

    public Task<Scope?> WidestScopeAsync(ResourceType resource, ResourceAction action, CancellationToken cancellationToken = default) =>
        _permissions.Value.WidestScopeAsync(resource, action, cancellationToken);

    public Task<CapabilityScope> GetCapabilityScopeAsync(KurinCapability capability, CancellationToken cancellationToken = default) =>
        _permissions.Value.GetCapabilityScopeAsync(capability, cancellationToken);

    public Task<KurinAccessPolicyModel> GetAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        _policies.Value.GetAsync(kurinKey, cancellationToken);

    public void Invalidate() =>
        _policies.Value.Invalidate();

    public Task<MemberFieldMaskModel> ForViewerAsync(CancellationToken cancellationToken = default) =>
        _fields.Value.ForViewerAsync(cancellationToken);

    public Task<ReauthenticationModel> VerifyAsync(Guid userKey, string? password, string? code, CancellationToken cancellationToken = default) =>
        _reauthentication.Value.VerifyAsync(userKey, password, code, cancellationToken);

    public Task<string?> GetSecurityStampAsync(Guid userKey, CancellationToken cancellationToken = default) =>
        _reauthentication.Value.GetSecurityStampAsync(userKey, cancellationToken);

    public Task<ResourceAccessDecisionModel> CheckAccessAsync(ResourceType resourceType, ResourceAction action, Guid resourceKey, CancellationToken cancellationToken = default) =>
        _access.Value.CheckAccessAsync(resourceType, action, resourceKey, cancellationToken);

    public Task<ResourceAccessDecisionModel> CheckAccessAsync(ResourceType resourceType, ResourceAction action, ResourceType scopeResourceType, Guid scopeResourceKey, CancellationToken cancellationToken = default) =>
        _access.Value.CheckAccessAsync(resourceType, action, scopeResourceType, scopeResourceKey, cancellationToken);

    public Task<ResourceAccessDecisionModel> CheckCapabilityAsync(KurinCapability capability, ResourceType scopeResourceType, Guid scopeResourceKey, CancellationToken cancellationToken = default) =>
        _access.Value.CheckCapabilityAsync(capability, scopeResourceType, scopeResourceKey, cancellationToken);

    public Task<ResourceAccessDecisionModel> CheckSeniorYouthRecordAsync(ResourceType resourceType, ResourceAction action, Guid memberKey, bool ownerMayChange = false, CancellationToken cancellationToken = default, KurinCapability? capability = null) =>
        _access.Value.CheckSeniorYouthRecordAsync(resourceType, action, memberKey, ownerMayChange, cancellationToken, capability);

    public Task<IReadOnlySet<KurinCapability>> ReachableCapabilitiesAsync(ResourceType scopeResourceType, Guid scopeResourceKey, CancellationToken cancellationToken = default) =>
        _access.Value.ReachableCapabilitiesAsync(scopeResourceType, scopeResourceKey, cancellationToken);

    public Task<IReadOnlyCollection<Guid>> GetLedGroupKeysAsync(Guid userKey, Guid kurinKey, CancellationToken cancellationToken = default) =>
        _scopes.Value.GetLedGroupKeysAsync(userKey, kurinKey, cancellationToken);

    public Task<bool> StandsInSeniorKurinAsync(ResourceType resourceType, Guid resourceKey, CancellationToken cancellationToken = default) =>
        _scopes.Value.StandsInSeniorKurinAsync(resourceType, resourceKey, cancellationToken);
}

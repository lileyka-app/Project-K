namespace ProjectK.Common.Contracts.IdentityModule;

/// <summary>
/// The identity module's door: accounts, sessions and the access engine every module asks before it
/// acts. It is the whole of the module's faces; a consumer that needs one face holds that face alone,
/// and the questions no face answers live here.
/// </summary>
public interface IIdentityModule :
    IAccessChangeStore,
    IAccountProvisioningService,
    ICurrentPermissions,
    IKurinAccessPolicyReader,
    IMemberFieldAccess,
    IReauthentication,
    IResourceAccessService,
    IResourceScopeReader
{
    /// <summary>
    /// The name each account goes by — first and last name, or the e-mail when it has none — for the
    /// given accounts in one read; an account that does not exist is left out.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, string>> GetAccountNamesAsync(IReadOnlyCollection<Guid> userKeys, CancellationToken cancellationToken = default);

    /// <summary>Whether the system settings require every privileged account to sign in with MFA.</summary>
    Task<bool> IsPrivilegedMfaRequiredAsync(CancellationToken cancellationToken = default);
}

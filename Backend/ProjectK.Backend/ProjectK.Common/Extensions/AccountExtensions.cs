using Microsoft.AspNetCore.Identity;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Enums.IdentityModule;

namespace ProjectK.Common.Extensions;

/// <summary>
/// <para>
/// The lookup behind every "my account" action: the caller acts on the account its token names.
/// A miss is answered as an expired sign-in, with the module's <c>AccountMissing</c>.
/// </para>
/// </summary>
public static class AccountExtensions
{
    /// <summary>
    /// The kurin the account has stepped into, or null when it never has. Every place that mints
    /// an access token must go through this, or a refresh would silently widen an admin back to
    /// system-wide access. The account used to carry a kurin of its own as a fallback; belonging
    /// is read from membership now (<c>AccessContextResolver</c>), so there is nothing to fall back to.
    /// </summary>
    public static Guid? ResolveScopeKurinKey(this AppUser user)
    {
        return Normalize(user.ActiveKurinKey);
    }

    private static Guid? Normalize(Guid? kurinKey)
    {
        return kurinKey is null || kurinKey == Guid.Empty ? null : kurinKey;
    }

    /// <summary>
    /// Whether the account may open a session at all. Suspended and archived accounts are refused
    /// at sign-in, at the second factor and at refresh alike — before any of this, those two
    /// statuses were written nowhere and read nowhere, so an administrator's only way to stop an
    /// account was to delete it. Accounts that never finished onboarding (<c>RegisteredInactive</c>,
    /// <c>PendingActivation</c>) are not refused here: the first has existed since before onboarding
    /// statuses did, and the second holds no password until activation makes it Active.
    /// </summary>
    public static bool CanSignIn(this AppUser user)
        => user.OnboardingStatus is not (OnboardingStatus.Suspended or OnboardingStatus.Archived);

    /// <summary>
    /// The account the signed-in caller holds a token for, or <c>null</c> when it is gone. Callers
    /// answer a <c>null</c> as an expired sign-in.
    /// </summary>
    public static Task<AppUser?> FindSignedInAsync(this UserManager<AppUser> userManager, Guid accountKey)
        => userManager.FindByIdAsync(accountKey.ToString());

    public static string ToClaimValue(this UserRole role) => role.ToString();
}

using Microsoft.AspNetCore.Identity;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Services;

/// <summary>
/// Asks a signed-in account to prove itself again before something it cannot take back. The same
/// checks sign-in makes, on the same counters: a wrong password counts towards the account's
/// sign-in pause, and a code is the authenticator's or a recovery code.
/// </summary>
internal interface IReauthenticationService
{
    Task<ReauthenticationModel> VerifyAsync(Guid userKey, string? password, string? code, CancellationToken cancellationToken = default);

    /// <summary>The account's current security stamp; null when the account is gone.</summary>
    Task<string?> GetSecurityStampAsync(Guid userKey, CancellationToken cancellationToken = default);
}

/// <summary>
/// The checks of sign-in, asked again of an account that is already in. Wrong answers count in
/// <see cref="ILoginThrottleService"/> like a sign-in's, so a session left open is no way around the
/// pause; a code is the authenticator's or a recovery code, as on <c>mfa/login-verify</c>.
/// </summary>
internal sealed class ReauthenticationService : IReauthenticationService
{
    private readonly UserManager<AppUser> _userManager;
    private readonly ILoginThrottleService _throttle;

    public ReauthenticationService(UserManager<AppUser> userManager, ILoginThrottleService throttle)
    {
        _userManager = userManager;
        _throttle = throttle;
    }

    public async Task<ReauthenticationModel> VerifyAsync(Guid userKey, string? password, string? code, CancellationToken cancellationToken = default)
    {
        var method = string.IsNullOrWhiteSpace(code) ? ReauthenticationMethod.Password : ReauthenticationMethod.Code;
        var user = await _userManager.FindByIdAsync(userKey.ToString());
        if (user is null)
        {
            return new ReauthenticationModel(ReauthenticationOutcome.Wrong, method);
        }

        // Codes count towards the same pause: six digits are guessed faster than a password.
        var email = user.Email ?? user.Id.ToString();
        if (_throttle.IsPaused(email))
        {
            return new ReauthenticationModel(ReauthenticationOutcome.Paused, method);
        }

        var result = method == ReauthenticationMethod.Password
            ? await VerifyPasswordAsync(user, password)
            : await VerifyCodeAsync(user, code!);
        if (result.Outcome == ReauthenticationOutcome.Wrong)
        {
            _throttle.RecordFailure(email);
        }
        else if (result.Succeeded && method == ReauthenticationMethod.Password)
        {
            _throttle.Reset(email);
        }

        return result;
    }

    public async Task<string?> GetSecurityStampAsync(Guid userKey, CancellationToken cancellationToken = default) =>
        (await _userManager.FindByIdAsync(userKey.ToString()))?.SecurityStamp;

    private async Task<ReauthenticationModel> VerifyPasswordAsync(AppUser user, string? password) =>
        string.IsNullOrEmpty(password) || !await _userManager.CheckPasswordAsync(user, password)
            ? new ReauthenticationModel(ReauthenticationOutcome.Wrong, ReauthenticationMethod.Password)
            : new ReauthenticationModel(ReauthenticationOutcome.Verified, ReauthenticationMethod.Password, user.SecurityStamp ?? string.Empty, NameOf(user));

    private async Task<ReauthenticationModel> VerifyCodeAsync(AppUser user, string code)
    {
        if (!user.TwoFactorEnabled)
        {
            return new ReauthenticationModel(ReauthenticationOutcome.NoSecondFactor, ReauthenticationMethod.Code);
        }

        var verificationCode = code.Replace(" ", string.Empty).Replace("-", string.Empty);
        var valid = await _userManager.VerifyTwoFactorTokenAsync(user, _userManager.Options.Tokens.AuthenticatorTokenProvider, verificationCode)
                    || (await _userManager.RedeemTwoFactorRecoveryCodeAsync(user, code.Trim())).Succeeded;

        return valid
            ? new ReauthenticationModel(ReauthenticationOutcome.Verified, ReauthenticationMethod.Code, user.SecurityStamp ?? string.Empty, NameOf(user))
            : new ReauthenticationModel(ReauthenticationOutcome.Wrong, ReauthenticationMethod.Code);
    }

    private static string? NameOf(AppUser user)
    {
        var name = NameRules.FirstLast(user.FirstName, user.LastName);
        return name.Length > 0 ? name : null;
    }
}

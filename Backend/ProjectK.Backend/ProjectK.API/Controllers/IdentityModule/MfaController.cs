using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ProjectK.API.Extensions;
using ProjectK.API.Security;
using ProjectK.BusinessLogic.Modules.IdentityModule.Features.Mfa;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Enums.Shared;

namespace ProjectK.API.Controllers.IdentityModule;

/// <summary>
/// The second factor: enrolling an authenticator app, its recovery codes, and the sign-in step that waits
/// for a code. Under <c>api/auth</c> with the rest of signing in.
/// </summary>
[Route("api/auth")]
[ApiController]
public class MfaController : ControllerBase
{
    private readonly IMediator _mediator;

    public MfaController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Returns the shared secret and QR payload for enrolling an authenticator app.
    /// </summary>
    /// <remarks>
    /// Enrolment is not finished until <c>mfa/enable</c> confirms a code from that app.
    /// </remarks>
    [Authorize(Policy = AuthorizationPolicies.RequireUser)]
    [EnableRateLimiting("AccountSecurityLimit")]
    [HttpGet("mfa/setup")]
    [ProducesResponseType(typeof(MfaSetupResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMfaSetup()
    {
        if (this.UserKey() is not { } userKey)
        {
            return this.UnreadableIdentity();
        }

        var query = new GetMfaSetupQuery(userKey);
        var response = await _mediator.Send(query);
        return response.ToActionResult(this);
    }

    /// <summary>
    /// Confirms a code from the authenticator app and turns the second factor on.
    /// </summary>
    /// <remarks>
    /// Answers with the recovery codes, which are shown once and never returned again, and with a
    /// fresh session: every other one is ended, and this device's new token already carries the
    /// second factor.
    /// </remarks>
    [Authorize(Policy = AuthorizationPolicies.RequireUser)]
    [EnableRateLimiting("AccountSecurityLimit")]
    [HttpPost("mfa/enable")]
    [ProducesResponseType(typeof(MfaEnableResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> EnableMfa([FromBody] MfaVerifyRequest request)
    {
        if (this.UserKey() is not { } userKey)
        {
            return this.UnreadableIdentity();
        }

        var command = new EnableMfaCommand(userKey, request.Code);
        var response = await _mediator.Send(command);
        if (response.Type == ResultType.Success && response.Data?.Tokens != null)
        {
            RefreshTokenCookie.Set(HttpContext, response.Data.Tokens.RefreshToken);
        }
        return response.ToActionResult(this);
    }

    /// <summary>
    /// Issues a new set of recovery codes and invalidates the previous set.
    /// </summary>
    [Authorize(Policy = AuthorizationPolicies.RequireUser)]
    [EnableRateLimiting("AccountSecurityLimit")]
    [HttpPost("mfa/recovery-codes")]
    [ProducesResponseType(typeof(MfaRecoveryCodesResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> RotateMfaRecoveryCodes([FromBody] MfaRecoveryCodesRequest request)
    {
        if (this.UserKey() is not { } userKey)
        {
            return this.UnreadableIdentity();
        }

        var command = new GenerateMfaRecoveryCodesCommand(userKey, request.CurrentPassword);
        var response = await _mediator.Send(command);
        return response.ToActionResult(this);
    }

    /// <summary>
    /// Completes a sign-in that stopped for the second factor, accepting a code or a recovery code.
    /// </summary>
    /// <remarks>
    /// Anonymous by necessity: the caller has proved the password but has no token yet. What they do hold
    /// is the short-lived <c>mfaToken</c> the password step answered with, and it is required here — a
    /// code on its own is not a sign-in. Carries the account-security rate limit, since it is the point
    /// where codes could be guessed.
    /// </remarks>
    [AllowAnonymous]
    [EnableRateLimiting("AccountSecurityLimit")]
    [HttpPost("mfa/login-verify")]
    [ProducesResponseType(typeof(LoginUserDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> VerifyMfaLogin([FromBody] MfaLoginRequest request, [FromQuery] bool addAccount = false)
    {
        var command = new VerifyMfaLoginCommand(request.Email, request.Code, request.RememberMe, request.MfaToken);
        var response = await _mediator.Send(command);
        if (response.Type == ResultType.Success && response.Data.Tokens != null)
        {
            await SavedSessionsCookie.KeepPreviousAsync(HttpContext, _mediator, addAccount, response.Data.UserKey);
            RefreshTokenCookie.Set(HttpContext, response.Data.Tokens.RefreshToken);
        }
        if (response.Type == ResultType.Success && response.Data.MfaTrust is { } trust)
        {
            MfaTrustCookie.Set(HttpContext, trust.Token, trust.ExpiresUtc);
        }
        return response.ToActionResult(this);
    }

    /// <summary>
    /// Reports whether the caller has a second factor, and whether their offices require one.
    /// </summary>
    /// <remarks>
    /// Enforcement is a policy decision, not an account setting: holding a privileged office can make the
    /// second factor mandatory for an account that had it switched off.
    /// </remarks>
    [Authorize(Policy = AuthorizationPolicies.RequireUser)]
    [EnableRateLimiting("AccountSecurityLimit")]
    [HttpGet("mfa/status")]
    [ProducesResponseType(typeof(MfaStatusDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMfaStatus()
    {
        var response = await _mediator.Send(new GetMfaStatusQuery());
        return response.ToActionResult(this);
    }
}

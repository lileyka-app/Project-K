using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Extensions;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Mfa;

/// <summary>
/// Finishes a sign-in that stopped for the second factor. <paramref name="MfaToken"/> is the
/// challenge the password step handed out for this account; the handler refuses without it.
/// </summary>
public sealed record VerifyMfaLoginCommand(string Email, string Code, bool RememberMe, string? MfaToken = null)
    : IRequest<ServiceResult<LoginUserDto>>;

internal sealed partial class VerifyMfaLoginCommandHandler(
    UserManager<AppUser> userManager,
    ILoginResponseService loginResponseService,
    ILogger<VerifyMfaLoginCommandHandler> logger,
    IActivityLogService activityLogger,
    IJwtService jwtService)
    : IRequestHandler<VerifyMfaLoginCommand, ServiceResult<LoginUserDto>>
{
    private const string InvalidCredentialsCode = IdentityErrors.InvalidCredentials;
    private const string InvalidCredentialsMessage = "Invalid verification code or recovery code.";

    public async Task<ServiceResult<LoginUserDto>> Handle(VerifyMfaLoginCommand request, CancellationToken cancellationToken)
    {
        // Suspended between the password step and this one is still suspended.
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user == null || !user.CanSignIn())
        {
            activityLogger.TrackFailedMfa(request.Email);
            return ServiceResult.Unauthorized(InvalidCredentialsCode, InvalidCredentialsMessage);
        }

        // The second factor is only ever the second one. The challenge is minted by the password
        // step for this account and lives a few minutes; without it, a code alone — read over a
        // shoulder, or a recovery code that leaked — was a complete sign-in.
        var challengedUserKey = string.IsNullOrWhiteSpace(request.MfaToken)
            ? null
            : jwtService.ReadMfaChallenge(request.MfaToken);

        if (challengedUserKey is null || challengedUserKey.Value != user.Id)
        {
            activityLogger.TrackFailedMfa(request.Email);
            return ServiceResult.Unauthorized(InvalidCredentialsCode, InvalidCredentialsMessage);
        }

        var verificationCode = request.Code.Replace(" ", string.Empty).Replace("-", string.Empty);
        var isTokenValid = await userManager.VerifyTwoFactorTokenAsync(
            user,
            userManager.Options.Tokens.AuthenticatorTokenProvider,
            verificationCode);

        if (!isTokenValid)
        {
            var recoveryCodeResult = await userManager.RedeemTwoFactorRecoveryCodeAsync(user, request.Code.Trim());
            if (!recoveryCodeResult.Succeeded)
            {
                activityLogger.TrackFailedMfa(request.Email);
                return ServiceResult.Unauthorized(InvalidCredentialsCode, InvalidCredentialsMessage);
            }

            LogRecoveryCodeLogin(logger, user.Id);
        }

        var response = await loginResponseService.CreateAsync(user, cancellationToken);

        // The code was right once on this device; the browser keeps that, so the next sign-ins
        // here skip the second factor until the trust runs out or the account's stamp changes.
        var trusted = response with { MfaTrust = jwtService.GenerateMfaTrustToken(user.Id, user.SecurityStamp ?? string.Empty) };

        return trusted;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Audit: User {UserId} successfully logged in using a recovery code.")]
    private static partial void LogRecoveryCodeLogin(ILogger logger, Guid userId);
}

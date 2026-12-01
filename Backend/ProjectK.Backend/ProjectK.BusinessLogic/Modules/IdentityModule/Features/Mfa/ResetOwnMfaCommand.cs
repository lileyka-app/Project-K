using Microsoft.AspNetCore.Identity;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Extensions;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Mfa;

public sealed record ResetOwnMfaCommand(Guid UserKey, string CurrentPassword) : IRequest<ServiceResult<Unit>>;

internal sealed class ResetOwnMfaCommandHandler(
    UserManager<AppUser> userManager,
    IActivityLogService activityLogger,
    RefreshTokenInvalidationService sessions)
    : IRequestHandler<ResetOwnMfaCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(ResetOwnMfaCommand request, CancellationToken cancellationToken)
    {
        var user = await userManager.FindSignedInAsync(request.UserKey);
        if (user == null)
        {
            return IdentityErrors.AccountMissing<Unit>();
        }

        if (string.IsNullOrWhiteSpace(request.CurrentPassword))
        {
            return ServiceResult<Unit>.Failure(ResultType.Unauthorized, IdentityErrors.InvalidCredentials, "Invalid credentials.");
        }

        var passwordValid = await userManager.CheckPasswordAsync(user, request.CurrentPassword);
        if (!passwordValid)
        {
            return ServiceResult<Unit>.Failure(ResultType.Unauthorized, IdentityErrors.InvalidCredentials, "Invalid credentials.");
        }

        var disableResult = await userManager.SetTwoFactorEnabledAsync(user, false);
        if (!disableResult.Succeeded)
        {
            return ServiceResult<Unit>.Failure(ResultType.BadRequest, IdentityErrors.MfaResetFailed, "Failed to reset MFA.");
        }

        var resetResult = await userManager.ResetAuthenticatorKeyAsync(user);
        if (!resetResult.Succeeded)
        {
            return ServiceResult<Unit>.Failure(ResultType.BadRequest, IdentityErrors.MfaResetFailed, "Failed to reset MFA.");
        }

        var updateResult = await userManager.UpdateAsync(user);
        if (updateResult.Succeeded)
        {
            // Only once the change is stored. RevokeAllAsync commits on its own, so ending
            // the sessions first signed every device out even when this update failed.
            await sessions.RevokeRefreshTokenAsync(user, cancellationToken);

            activityLogger.LogAudit(
                action: "Account.MfaReset",
                actorUserId: user.Id,
                targetUserId: user.Id,
                reason: "User reset their own MFA.");
            return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
        }

        return ServiceResult<Unit>.Failure(ResultType.BadRequest, IdentityErrors.MfaResetFailed, "Failed to reset MFA.");
    }
}

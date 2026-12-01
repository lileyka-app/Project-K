using Microsoft.AspNetCore.Identity;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Extensions;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Mfa;

public sealed record DisableOwnMfaCommand(Guid UserKey, string CurrentPassword) : IRequest<ServiceResult<Unit>>;

internal sealed class DisableOwnMfaCommandHandler(
    UserManager<AppUser> userManager,
    IActivityLogService activityLogger,
    RefreshTokenInvalidationService sessions,
    IAccessContextService access)
    : IRequestHandler<DisableOwnMfaCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(DisableOwnMfaCommand request, CancellationToken cancellationToken)
    {
        var user = await userManager.FindSignedInAsync(request.UserKey);
        if (user == null)
        {
            return IdentityErrors.AccountMissing<Unit>();
        }

        if (string.IsNullOrWhiteSpace(request.CurrentPassword)
            || !await userManager.CheckPasswordAsync(user, request.CurrentPassword))
        {
            return ServiceResult<Unit>.Failure(ResultType.Unauthorized, IdentityErrors.InvalidCredentials, "Invalid credentials.");
        }

        var roles = (await access.ResolveAsync(user, cancellationToken)).Roles;
        if (RolePermissionRules.GrantsWholeKurinManagement(roles))
        {
            return ServiceResult<Unit>.Failure(ResultType.Forbidden, IdentityErrors.MfaRequired, "Privileged users must keep MFA enabled. Reset MFA to reconfigure it.");
        }

        if (!user.TwoFactorEnabled)
        {
            return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
        }

        var disableResult = await userManager.SetTwoFactorEnabledAsync(user, false);
        if (!disableResult.Succeeded)
        {
            return ServiceResult<Unit>.Failure(ResultType.BadRequest, IdentityErrors.MfaDisableFailed, "Failed to disable MFA.");
        }

        var updateResult = await userManager.UpdateAsync(user);
        if (updateResult.Succeeded)
        {
            // Only once the change is stored. RevokeAllAsync commits on its own, so ending
            // the sessions first signed every device out even when this update failed.
            await sessions.RevokeRefreshTokenAsync(user, cancellationToken);

            activityLogger.LogAudit(
                action: "Account.MfaDisabled",
                actorUserId: user.Id,
                targetUserId: user.Id,
                reason: "User disabled their own MFA.");
            return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
        }

        return ServiceResult<Unit>.Failure(ResultType.BadRequest, IdentityErrors.MfaDisableFailed, "Failed to disable MFA.");
    }
}

using Microsoft.AspNetCore.Identity;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Extensions;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Mfa;

public sealed record ResetUserMfaCommand(Guid TargetUserKey) : IRequest<ServiceResult<Unit>>;

internal sealed class ResetUserMfaCommandHandler(
    UserManager<AppUser> userManager,
    ICurrentUserContext currentUserContext,
    IActivityLogService activityLogger,
    RefreshTokenInvalidationService sessions,
    IAccessContextService access,
    IKurinModule memberships)
    : IRequestHandler<ResetUserMfaCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(ResetUserMfaCommand request, CancellationToken cancellationToken)
    {
        var targetUser = await userManager.FindByIdAsync(request.TargetUserKey.ToString());
        if (targetUser == null)
        {
            return ServiceResult<Unit>.Failure(ResultType.NotFound, IdentityErrors.UserNotFound, "Target user not found.");
        }

        var isAdmin = currentUserContext.IsAdmin();
        var isKurinManager = !isAdmin && currentUserContext.CanManageWholeKurin();
        if (!isAdmin && !isKurinManager)
        {
            return ServiceResult<Unit>.Failure(ResultType.Forbidden, IdentityErrors.Forbidden, "You do not have permission to perform this action.");
        }

        var targetRoles = (await access.ResolveAsync(targetUser, cancellationToken)).Roles;
        if (isKurinManager)
        {
            // Asked of membership, never of AppUser.KurinKey: that field is a snapshot taken
            // when the account was opened and nothing updates it afterwards, so someone who has
            // since moved on still carries their old kurin — and resetting MFA is the one lever
            // that hands an account to whoever pulls it.
            var managerKurinKey = currentUserContext.KurinKey;
            var targetKurinKeys = await memberships.GetKurinKeysForAccountAsync(targetUser.Id, cancellationToken);
            if (!managerKurinKey.HasValue || !targetKurinKeys.Contains(managerKurinKey.Value))
            {
                return ServiceResult<Unit>.Failure(ResultType.Forbidden, IdentityErrors.Forbidden, "Kurin managers can reset MFA only in their own Kurin.");
            }

            if (RolePermissionRules.GrantsWholeKurinManagement(targetRoles))
            {
                return ServiceResult<Unit>.Failure(ResultType.Forbidden, IdentityErrors.CannotResetPrivilegedMfa, "Kurin managers cannot reset MFA for privileged users.");
            }
        }

        if (targetUser.TwoFactorEnabled)
        {
            var disableResult = await userManager.SetTwoFactorEnabledAsync(targetUser, false);
            if (!disableResult.Succeeded)
            {
                return ServiceResult<Unit>.Failure(ResultType.BadRequest, IdentityErrors.MfaResetFailed, "Failed to reset MFA.");
            }
        }

        var resetResult = await userManager.ResetAuthenticatorKeyAsync(targetUser);
        if (!resetResult.Succeeded)
        {
            return ServiceResult<Unit>.Failure(ResultType.BadRequest, IdentityErrors.MfaResetFailed, "Failed to reset MFA.");
        }

        var updateResult = await userManager.UpdateAsync(targetUser);
        if (updateResult.Succeeded)
        {
            // Only once the change is stored. RevokeAllAsync commits on its own, so ending
            // the sessions first signed every device out even when this update failed.
            await sessions.RevokeRefreshTokenAsync(targetUser, cancellationToken);

            activityLogger.LogAudit(
                action: "Admin.UserMfaReset",
                actorUserId: currentUserContext.UserId,
                targetUserId: targetUser.Id,
                reason: "Privileged user reset MFA for another account.");
            return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
        }

        return ServiceResult<Unit>.Failure(ResultType.BadRequest, IdentityErrors.MfaResetFailed, "Failed to reset MFA.");
    }
}

using Microsoft.AspNetCore.Identity;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Extensions;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Account;

public sealed record ChangeOwnPasswordCommand(Guid UserKey, string CurrentPassword, string NewPassword)
    : IRequest<ServiceResult<Unit>>;

internal sealed class ChangeOwnPasswordCommandHandler(
    UserManager<AppUser> userManager,
    IActivityLogService activityLogger,
    RefreshTokenInvalidationService sessions)
    : IRequestHandler<ChangeOwnPasswordCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(ChangeOwnPasswordCommand request, CancellationToken cancellationToken)
    {
        var user = await userManager.FindSignedInAsync(request.UserKey);
        if (user == null)
        {
            return IdentityErrors.AccountMissing<Unit>();
        }

        var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            return ServiceResult<Unit>.Failure(ResultType.BadRequest, IdentityErrors.PasswordChangeFailed, "Failed to change password. Please check your current password and try again.");
        }

        var updateResult = await userManager.UpdateAsync(user);
        if (updateResult.Succeeded)
        {
            // Only once the change is stored. RevokeAllAsync commits on its own, so ending
            // the sessions first signed every device out even when this update failed.
            await sessions.RevokeRefreshTokenAsync(user, cancellationToken);

            activityLogger.LogAudit(
                action: "Account.PasswordChanged",
                actorUserId: user.Id,
                targetUserId: user.Id,
                reason: "User changed their own password.");
            return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
        }

        return ServiceResult<Unit>.Failure(ResultType.BadRequest, IdentityErrors.PasswordChangeFailed, "Failed to change password. Please try again.");
    }
}

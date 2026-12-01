using Microsoft.AspNetCore.Identity;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Extensions;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Users;

public sealed record ChangeUserRoleCommand(Guid TargetUserId, UserRole NewRole) : IRequest<ServiceResult<Unit>>;

internal sealed class ChangeUserRoleCommandHandler(
    UserManager<AppUser> userManager,
    ICurrentUserContext currentUserContext,
    IActivityLogService activityLogger,
    IAccessChangeService accessChanges)
    : IRequestHandler<ChangeUserRoleCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(ChangeUserRoleCommand request, CancellationToken cancellationToken)
    {
        // Get target user
        var targetUser = await userManager.FindByIdAsync(request.TargetUserId.ToString());
        if (targetUser == null)
        {
            return IdentityErrors.TargetNotFound<Unit>();
        }

        // Only admins manage the system Admin role. Kurin-level roles come from діловодські
        // offices (the Leadership screen) and are synced automatically, not set here.
        if (!currentUserContext.IsAdmin())
        {
            return ServiceResult<Unit>.Failure(ResultType.Forbidden, IdentityErrors.AdminOnly, "Only admins can change system roles.");
        }

        var currentRoles = await userManager.GetRolesAsync(targetUser);
        var isCurrentlyAdmin = currentRoles.Contains(SystemRoleRules.Admin, StringComparer.OrdinalIgnoreCase);

        if (request.NewRole == UserRole.Admin)
        {
            if (isCurrentlyAdmin)
            {
                return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
            }

            var addResult = await userManager.AddToRoleAsync(targetUser, SystemRoleRules.Admin);
            if (!addResult.Succeeded)
            {
                return ServiceResult<Unit>.Failure(ResultType.BadRequest, IdentityErrors.AdminRoleNotGranted, "Failed to grant admin role.");
            }
        }
        else
        {
            if (isCurrentlyAdmin)
            {
                var removeResult = await userManager.RemoveFromRoleAsync(targetUser, SystemRoleRules.Admin);
                if (!removeResult.Succeeded)
                {
                    return ServiceResult<Unit>.Failure(ResultType.BadRequest, IdentityErrors.AdminRoleNotRevoked, "Failed to revoke admin role.");
                }
            }

            if (!currentRoles.Contains(SystemRoleRules.Member, StringComparer.OrdinalIgnoreCase))
            {
                await userManager.AddToRoleAsync(targetUser, SystemRoleRules.Member);
            }
        }

        accessChanges.MarkUser(targetUser.Id);

        activityLogger.LogAudit(
            action: "Admin.UserRoleChanged",
            actorUserId: currentUserContext.UserId,
            targetUserId: targetUser.Id,
            reason: $"System role changed to {request.NewRole}.");

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

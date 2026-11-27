using MediatR;
using Microsoft.AspNetCore.Identity;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Extensions;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Mfa;

public sealed record DisableOwnMfaCommand(Guid UserKey, string CurrentPassword) : IRequest<ServiceResult<Unit>>;

internal sealed class DisableOwnMfaCommandHandler : IRequestHandler<DisableOwnMfaCommand, ServiceResult<Unit>>
{
    private readonly UserManager<AppUser> _userManager;
    private readonly RefreshTokenInvalidationService _sessions;
    private readonly IActivityLogService _activityLogger;
    private readonly IPermissionContextService _access;

    public DisableOwnMfaCommandHandler(
        UserManager<AppUser> userManager,
        IActivityLogService activityLogger,
        RefreshTokenInvalidationService sessions,
        IPermissionContextService access)
    {
        _userManager = userManager;
        _activityLogger = activityLogger;
        _sessions = sessions;
        _access = access;
    }

    public async Task<ServiceResult<Unit>> Handle(DisableOwnMfaCommand request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindSignedInAsync(request.UserKey);
        if (user == null)
        {
            return IdentityErrors.AccountMissing<Unit>();
        }

        if (string.IsNullOrWhiteSpace(request.CurrentPassword)
            || !await _userManager.CheckPasswordAsync(user, request.CurrentPassword))
        {
            return ServiceResult<Unit>.Failure(ResultType.Unauthorized, IdentityErrors.InvalidCredentials, "Invalid credentials.");
        }

        var roles = (await _access.ResolveAsync(user, cancellationToken)).Roles;
        if (RolePermissionRules.GrantsWholeKurinManagement(roles))
        {
            return ServiceResult<Unit>.Failure(ResultType.Forbidden, IdentityErrors.MfaRequired, "Privileged users must keep MFA enabled. Reset MFA to reconfigure it.");
        }

        if (!user.TwoFactorEnabled)
        {
            return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
        }

        var disableResult = await _userManager.SetTwoFactorEnabledAsync(user, false);
        if (!disableResult.Succeeded)
        {
            return ServiceResult<Unit>.Failure(ResultType.BadRequest, IdentityErrors.MfaDisableFailed, "Failed to disable MFA.");
        }

        var updateResult = await _userManager.UpdateAsync(user);
        if (updateResult.Succeeded)
        {
            // Only once the change is stored. RevokeAllAsync commits on its own, so ending
            // the sessions first signed every device out even when this update failed.
            await _sessions.RevokeRefreshTokenAsync(user, cancellationToken);

            _activityLogger.LogAudit(
                action: "Account.MfaDisabled",
                actorUserId: user.Id,
                targetUserId: user.Id,
                reason: "User disabled their own MFA.");
            return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
        }

        return ServiceResult<Unit>.Failure(ResultType.BadRequest, IdentityErrors.MfaDisableFailed, "Failed to disable MFA.");
    }
}

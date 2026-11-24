using MediatR;
using Microsoft.AspNetCore.Identity;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Extensions;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Users;

/// <summary>Lets a suspended account sign in again. Sessions are not restored; the person signs in anew.</summary>
public sealed record RestoreUserCommand(Guid TargetUserKey) : IRequest<ServiceResult<Unit>>;

internal sealed class RestoreUserCommandHandler : IRequestHandler<RestoreUserCommand, ServiceResult<Unit>>
{
    private readonly UserManager<AppUser> _userManager;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IActivityLogService _activityLogger;

    public RestoreUserCommandHandler(
        UserManager<AppUser> userManager,
        ICurrentUserContext currentUserContext,
        IActivityLogService activityLogger)
    {
        _userManager = userManager;
        _currentUserContext = currentUserContext;
        _activityLogger = activityLogger;
    }

    public async Task<ServiceResult<Unit>> Handle(RestoreUserCommand request, CancellationToken cancellationToken)
    {
        var target = await _userManager.FindByIdAsync(request.TargetUserKey.ToString());
        if (target is null)
        {
            return IdentityErrors.TargetNotFound<Unit>();
        }

        if (target.CanSignIn())
        {
            return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
        }

        target.OnboardingStatus = OnboardingStatus.Active;
        var update = await _userManager.UpdateAsync(target);
        if (!update.Succeeded)
        {
            return ServiceResult<Unit>.Failure(ResultType.BadRequest, IdentityErrors.RestoreFailed, "Failed to restore the account.");
        }

        _activityLogger.LogAudit(
            action: "Admin.UserRestored",
            actorUserId: _currentUserContext.UserId,
            targetUserId: target.Id,
            reason: "Administrator restored a suspended account.");

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

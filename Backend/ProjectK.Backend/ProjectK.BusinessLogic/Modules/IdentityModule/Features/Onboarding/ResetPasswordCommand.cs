using FluentValidation;
using Microsoft.AspNetCore.Identity;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Enums.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Onboarding;

public sealed record ResetPasswordCommand(string Email, string Token, string NewPassword) : IRequest<ServiceResult<Unit>>;

internal sealed class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(command => command.Email).NotEmpty().EmailAddress();
        RuleFor(command => command.Token).NotEmpty();
        // Presence only; password complexity stays with the Identity password policy.
        RuleFor(command => command.NewPassword).NotEmpty();
    }
}

internal sealed class ResetPasswordCommandHandler(
    UserManager<AppUser> userManager,
    IActivityLogService activityLogger,
    RefreshTokenInvalidationService sessions)
    : IRequestHandler<ResetPasswordCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user == null || user.OnboardingStatus != OnboardingStatus.Active)
        {
            return ServiceResult<Unit>.Failure(ResultType.BadRequest, IdentityErrors.InvalidResetAttempt, "Invalid reset attempt. Please check your email or token.");
        }

        var result = await userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (!result.Succeeded)
        {
            return ServiceResult<Unit>.Failure(ResultType.BadRequest, IdentityErrors.InvalidResetAttempt, "Invalid reset attempt. Please check your email or token.");
        }

        // A reset is what someone does when they suspect the password is known: a session opened
        // with the old one must not outlive it, here as on every other password change.
        await sessions.RevokeRefreshTokenAsync(user, cancellationToken);

        activityLogger.LogAudit(
            action: "Account.PasswordResetCompleted",
            actorUserId: user.Id,
            targetUserId: user.Id,
            email: user.Email,
            reason: "Password reset completed with reset token.");

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

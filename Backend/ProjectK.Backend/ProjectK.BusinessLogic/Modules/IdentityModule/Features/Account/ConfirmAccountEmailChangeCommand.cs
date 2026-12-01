using System.Net.Mail;
using Microsoft.AspNetCore.Identity;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Events.IdentityModule;
using ProjectK.Common.Extensions;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Account;

public sealed record ConfirmAccountEmailChangeCommand(Guid UserKey, string Email, string Token)
    : IRequest<ServiceResult<AccountSettingsDto>>;

internal sealed class ConfirmAccountEmailChangeCommandHandler(
    UserManager<AppUser> userManager,
    IDomainEventPublisher events,
    IMediator mediator,
    IActivityLogService activityLogger,
    RefreshTokenInvalidationService sessions)
    : IRequestHandler<ConfirmAccountEmailChangeCommand, ServiceResult<AccountSettingsDto>>
{
    public async Task<ServiceResult<AccountSettingsDto>> Handle(ConfirmAccountEmailChangeCommand request, CancellationToken cancellationToken)
    {
        var user = await userManager.FindSignedInAsync(request.UserKey);
        if (user == null)
        {
            return IdentityErrors.AccountMissing<AccountSettingsDto>();
        }

        var email = request.Email.Trim();
        if (!MailAddress.TryCreate(email, out _))
        {
            return ServiceResult<AccountSettingsDto>.Failure(ResultType.BadRequest, IdentityErrors.InvalidEmail, "Invalid email format.");
        }

        var existingUser = await userManager.FindByEmailAsync(email);
        if (existingUser != null && existingUser.Id != user.Id)
        {
            return ServiceResult<AccountSettingsDto>.Failure(ResultType.Conflict, IdentityErrors.EmailAlreadyInUse, "Email is already in use.");
        }

        var changeEmailResult = await userManager.ChangeEmailAsync(user, email, request.Token);
        if (!changeEmailResult.Succeeded)
        {
            return ServiceResult<AccountSettingsDto>.Failure(ResultType.BadRequest, IdentityErrors.InvalidToken, "Invalid or expired email confirmation token.");
        }

        user.UserName = email;
        user.NormalizedUserName = userManager.NormalizeName(email);
        var updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            return ServiceResult<AccountSettingsDto>.Failure(ResultType.BadRequest, IdentityErrors.UpdateFailed, "Failed to update profile.");
        }

        // Only once the change is stored. RevokeAllAsync commits on its own, so ending the
        // sessions first signed every device out even when this update failed.
        await sessions.RevokeRefreshTokenAsync(user, cancellationToken);

        activityLogger.LogAudit(
            action: "Account.EmailChangeConfirmed",
            actorUserId: user.Id,
            newEmail: email,
            reason: "Email change confirmed.");

        await events.PublishAsync(new AccountEmailChanged(user.Id, email), cancellationToken);

        return await mediator.Send(new GetAccountSettingsQuery(user.Id), cancellationToken);
    }
}

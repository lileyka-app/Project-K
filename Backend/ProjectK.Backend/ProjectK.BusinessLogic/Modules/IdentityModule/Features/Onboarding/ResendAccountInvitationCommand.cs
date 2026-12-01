using ProjectK.BusinessLogic.Behaviors;
using ProjectK.Common.Contracts.NotificationsModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Onboarding;

public sealed record ResendAccountInvitationCommand(Guid WaitlistEntryKey) : IRequest<ServiceResult<Guid>>, ITransactionalRequest;

internal sealed class ResendAccountInvitationCommandHandler(
    IUnitOfWork unitOfWork,
    IEmailService emailService,
    TimeProvider timeProvider)
    : IRequestHandler<ResendAccountInvitationCommand, ServiceResult<Guid>>
{
    public async Task<ServiceResult<Guid>> Handle(ResendAccountInvitationCommand request, CancellationToken cancellationToken)
    {
        var entry = await unitOfWork.WaitlistEntries.GetByKeyAsync(request.WaitlistEntryKey, cancellationToken);
        if (entry == null)
        {
            return ServiceResult<Guid>.Failure(ResultType.NotFound, IdentityErrors.WaitlistEntryNotFound, "Waitlist entry not found.");
        }

        // Holding no live invitation is the normal state of someone who needs one resent: theirs
        // expired, or retention swept it up. Refusing here left the panel unable to help exactly
        // the people it exists for, so a resend now issues one whether or not it replaces.
        var invitation = await unitOfWork.AccountInvitations.GetActiveByWaitlistEntryKeyAsync(request.WaitlistEntryKey, cancellationToken);
        var targetUser = await unitOfWork.Users.GetByEmailAsync(entry.Email, cancellationToken);

        var newInvitation = new AccountInvitation
        {
            AccountInvitationKey = Guid.NewGuid(),
            Token = Guid.NewGuid().ToString("N"),
            WaitlistEntryKey = entry.WaitlistEntryKey,
            TargetUserKey = invitation?.TargetUserKey ?? targetUser?.Id,
            ExpiresAtUtc = timeProvider.GetUtcNow().UtcDateTime.AddDays(OnboardingRules.InvitationLifetimeDays)
        };

        await emailService.SendAccountInvitationEmailAsync(entry.Email, newInvitation.Token, cancellationToken);

        if (invitation is not null)
        {
            invitation.IsRevoked = true;
            unitOfWork.AccountInvitations.Update(invitation, cancellationToken);
        }

        unitOfWork.AccountInvitations.Create(newInvitation, cancellationToken);

        entry.InvitationSentAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        unitOfWork.WaitlistEntries.Update(entry, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ServiceResult<Guid>(ResultType.Success, newInvitation.AccountInvitationKey);
    }
}

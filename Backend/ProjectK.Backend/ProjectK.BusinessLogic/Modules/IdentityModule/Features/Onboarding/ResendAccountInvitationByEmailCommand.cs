using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using ProjectK.BusinessLogic.Behaviors;
using ProjectK.Common.Contracts.NotificationsModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Onboarding;

public sealed record ResendAccountInvitationByEmailCommand(string Email) : IRequest<ServiceResult<Unit>>, ITransactionalRequest;

internal sealed class ResendAccountInvitationByEmailCommandValidator : AbstractValidator<ResendAccountInvitationByEmailCommand>
{
    public ResendAccountInvitationByEmailCommandValidator()
    {
        RuleFor(command => command.Email)
            .NotEmpty()
            .EmailAddress();
    }
}

internal sealed partial class ResendAccountInvitationByEmailCommandHandler(
    UserManager<AppUser> userManager,
    IUnitOfWork unitOfWork,
    IEmailService emailService,
    TimeProvider timeProvider,
    ILogger<ResendAccountInvitationByEmailCommandHandler> logger)
    : IRequestHandler<ResendAccountInvitationByEmailCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(
        ResendAccountInvitationByEmailCommand request,
        CancellationToken cancellationToken)
    {
        // Every exit from here answers the same, so each one says in the log which it was. Without
        // that, a request that quietly sent nothing reads exactly like one that sent a letter,
        // which is how this endpoint looked healthy while helping nobody.
        //
        // What none of these lines carry is who: no address, no account key, no status of one.
        // This endpoint exists to refuse to tell a stranger whether an address is known, and
        // writing that same answer into the log would only move the disclosure, not avoid it.
        // The request's own trace id is what ties a line back to an attempt.
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is null)
        {
            LogResendForUnknownAddress(logger);
            return Unit.Value;
        }

        if (user.OnboardingStatus != OnboardingStatus.PendingActivation)
        {
            LogResendForActiveAccount(logger);
            return Unit.Value;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var entry = await unitOfWork.WaitlistEntries.GetByEmailAsync(user.Email!, cancellationToken);
        var entryIsNew = entry is null;

        // An invitation hangs off a queue entry, and retention deleted that entry out from under
        // accounts still waiting to activate — taking their invitations with it, since the key
        // cascades. Rebuilding the entry is what lets such a person be invited at all.
        entry ??= OpenApprovedWaitlistEntry(user, now);
        if (entryIsNew)
        {
            LogAnAccountAwaitingActivationHadNo(logger);
        }

        var newInvitation = new AccountInvitation
        {
            AccountInvitationKey = Guid.NewGuid(),
            Token = Guid.NewGuid().ToString("N"),
            WaitlistEntryKey = entry.WaitlistEntryKey,
            TargetUserKey = user.Id,
            ExpiresAtUtc = now.AddDays(OnboardingRules.InvitationLifetimeDays)
        };

        // The letter goes first, and nothing is written until it is away. A send that throws must
        // leave the account exactly as it was: the invitation they already hold keeps working, and
        // no second live token is left behind for the next resend to pick between.
        try
        {
            await emailService.SendAccountInvitationEmailAsync(user.Email!, newInvitation.Token, cancellationToken);
        }
        catch (Exception exception)
        {
            // Answering differently here would say the address is one we know. The caller is told
            // the same thing an unknown address is told, and the failure is left in the log.
            LogCouldNotSendAReplacementInvitation(logger, exception);

            return Unit.Value;
        }

        if (entryIsNew)
        {
            unitOfWork.WaitlistEntries.Create(entry, cancellationToken);
        }
        else
        {
            entry.InvitationSentAtUtc = now;
            unitOfWork.WaitlistEntries.Update(entry, cancellationToken);
        }

        // One save: a person is never left holding two live invitations. Revoking by account
        // rather than by entry matters for anyone whose older tokens hang off an entry that is no
        // longer the one their address finds.
        var live = await unitOfWork.AccountInvitations.GetActiveForTargetUserAsync(user.Id, cancellationToken);
        foreach (var invitation in live)
        {
            invitation.IsRevoked = true;
            unitOfWork.AccountInvitations.Update(invitation, cancellationToken);
        }

        unitOfWork.AccountInvitations.Create(newInvitation, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        LogAReplacementInvitationWasSent(logger);

        return Unit.Value;
    }

    /// <summary>
    /// The queue entry an invitation has to hang off, rebuilt for an account whose own entry is
    /// gone. It is written already approved because the account it describes was approved once:
    /// this restores the record of that, and never creates an account.
    /// </summary>
    private static WaitlistEntry OpenApprovedWaitlistEntry(AppUser user, DateTime now) => new()
    {
        WaitlistEntryKey = Guid.NewGuid(),
        FirstName = user.FirstName,
        LastName = user.LastName,
        Email = user.Email!,
        PhoneNumber = user.PhoneNumber ?? string.Empty,
        DateOfBirth = DateTime.UnixEpoch,
        IsKurinLeaderCandidate = false,
        VerificationStatus = WaitlistVerificationStatus.ApprovedForInvitation,
        RequestedAtUtc = now,
        ReviewedAtUtc = now,
        ApprovedAtUtc = now,
        InvitationSentAtUtc = now
    };

    [LoggerMessage(Level = LogLevel.Information, Message = "An invitation resend was asked for an address no account holds; nothing was sent.")]
    private static partial void LogResendForUnknownAddress(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "An invitation resend was asked for an account that is not awaiting activation; nothing was sent.")]
    private static partial void LogResendForActiveAccount(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "An account awaiting activation had no waitlist entry for an invitation to hang off; one was rebuilt from the account.")]
    private static partial void LogAnAccountAwaitingActivationHadNo(ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "Could not send a replacement invitation; nothing was changed for the account.")]
    private static partial void LogCouldNotSendAReplacementInvitation(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Information, Message = "A replacement invitation was sent.")]
    private static partial void LogAReplacementInvitationWasSent(ILogger logger);
}

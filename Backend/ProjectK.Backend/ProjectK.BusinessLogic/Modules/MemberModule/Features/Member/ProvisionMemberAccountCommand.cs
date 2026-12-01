using Microsoft.Extensions.Logging;
using ProjectK.Common.Contracts.NotificationsModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Events.MemberModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.MemberModule;

namespace ProjectK.BusinessLogic.Modules.MemberModule.Features.Member;

/// <summary>
/// Gives an existing member the account they sign in with: a pending user, a waitlist entry
/// recorded as already approved, and the invitation email. Answers with the account's key and
/// whether the letter went out — a failed send does not undo the account.
/// </summary>
public sealed record ProvisionMemberAccountCommand(Guid MemberKey) : IRequest<ServiceResult<MemberAccountInvitationModel>>;

internal sealed class ProvisionMemberAccountCommandHandler(
    IUnitOfWork unitOfWork,
    IIdentityModule accountProvisioning,
    IDomainEventPublisher events,
    IEmailService emailService,
    ILogger<ProvisionMemberAccountCommandHandler> logger)
    : IRequestHandler<ProvisionMemberAccountCommand, ServiceResult<MemberAccountInvitationModel>>
{
    public async Task<ServiceResult<MemberAccountInvitationModel>> Handle(
        ProvisionMemberAccountCommand request,
        CancellationToken cancellationToken)
    {
        var member = await unitOfWork.Members.GetByKeyAsync(request.MemberKey, cancellationToken);
        if (member is null)
        {
            return ServiceResult<MemberAccountInvitationModel>.Failure(ResultType.NotFound, MemberErrors.MemberNotFound, "No such member.");
        }

        if (member.UserKey.HasValue)
        {
            return ServiceResult<MemberAccountInvitationModel>.Failure(ResultType.Conflict, MemberErrors.AccountAlreadyLinked, "This member already has an account.");
        }

        var availability = await accountProvisioning.CheckAvailabilityAsync(member.Email, cancellationToken);
        if (availability != AccountAvailability.Available)
        {
            return ServiceResult<MemberAccountInvitationModel>.Failure(ResultType.Conflict, MemberErrors.AccountEmailTaken, "This email is already used by another account or registration.");
        }

        var provisioned = await accountProvisioning.ProvisionAsync(
            new AccountProvisioningRequestModel(
                member.Email,
                member.FirstName,
                member.LastName,
                WaitlistEntryKey: null,
                member.PhoneNumber,
                member.DateOfBirth),
            cancellationToken);

        if (provisioned.Type != ResultType.Success || provisioned.Data is null)
        {
            return ServiceResult<MemberAccountInvitationModel>.Failure(
                provisioned.Type,
                provisioned.ErrorCode ?? MemberErrors.UserNotCreated,
                provisioned.ErrorMessage ?? "Failed to create user account for member.");
        }

        member.UserKey = provisioned.Data.UserKey;
        unitOfWork.Members.Update(member, cancellationToken);
        await events.PublishAsync(
            new MemberAccountLinked(member.MemberKey, provisioned.Data.UserKey),
            cancellationToken);

        var changes = await unitOfWork.SaveChangesAsync(cancellationToken);
        if (changes <= 0)
        {
            return ServiceResult<MemberAccountInvitationModel>.Failure(ResultType.InternalServerError, MemberErrors.MemberNotSaved, "The account link could not be saved.");
        }

        // Everything above is already committed, so a send that throws must not turn into a
        // failure: the провід was told "not created" while the member and the account stood, and
        // the retry then hit a taken address. The account is reported as opened, the letter as not
        // sent, and it can be sent again from the member.
        try
        {
            await emailService.SendAccountInvitationEmailAsync(
                member.Email,
                provisioned.Data.InvitationToken,
                cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "An account was opened for a member, but the invitation letter could not be sent.");
            return new ServiceResult<MemberAccountInvitationModel>(
                ResultType.Success,
                new MemberAccountInvitationModel(provisioned.Data.UserKey, Sent: false));
        }

        return new ServiceResult<MemberAccountInvitationModel>(
            ResultType.Success,
            new MemberAccountInvitationModel(provisioned.Data.UserKey, Sent: true));
    }
}

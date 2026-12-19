using Microsoft.Extensions.Logging;
using ProjectK.Common.Contracts.NotificationsModule;

namespace ProjectK.BusinessLogic.Modules.MemberModule.Features.Member;

/// <summary>
/// Sends a member whose account nobody has claimed yet a fresh invitation, to the address on their
/// record. Every invitation sent before stops working, so a letter that went astray cannot be used
/// after its replacement. Answers with the account's key; a letter that could not be sent answers
/// <c>InvitationNotSent</c> and changes no invitation.
/// </summary>
public sealed record ResendMemberAccountInvitationCommand(Guid MemberKey) : IRequest<ServiceResult<Guid>>;

internal sealed partial class ResendMemberAccountInvitationCommandHandler(
    IUnitOfWork unitOfWork,
    IIdentityModule accounts,
    IEmailService emailService,
    ILogger<ResendMemberAccountInvitationCommandHandler> logger)
    : IRequestHandler<ResendMemberAccountInvitationCommand, ServiceResult<Guid>>
{
    public async Task<ServiceResult<Guid>> Handle(
        ResendMemberAccountInvitationCommand request,
        CancellationToken cancellationToken)
    {
        var member = await unitOfWork.Members.GetByKeyAsync(request.MemberKey, cancellationToken);
        if (member is null)
        {
            return ServiceResult.NotFound(MemberErrors.MemberNotFound, "No such member.");
        }

        if (!member.UserKey.HasValue)
        {
            return ServiceResult.Conflict(MemberErrors.NoAccount, "This member has no account to invite to.");
        }

        var reissued = await accounts.ReissueAccountInvitationAsync(member.UserKey.Value, member.Email, cancellationToken);
        if (reissued.Type != ResultType.Success || reissued.Data is null)
        {
            return new ServiceResult.Failure(
                reissued.Type,
                reissued.ErrorCode ?? MemberErrors.InvitationNotIssued,
                reissued.ErrorMessage ?? "Could not issue a new invitation.");
        }

        // The letter goes before the save: a send that throws leaves the invitations as they were,
        // and the one the person already holds keeps working.
        try
        {
            await emailService.SendAccountInvitationEmailAsync(member.Email, reissued.Data.InvitationToken, cancellationToken);
        }
        catch (Exception exception)
        {
            LogAReplacementInvitationForAMember(logger, exception);
            return ServiceResult.InternalServerError(
                MemberErrors.InvitationNotSent,
                "The invitation letter could not be sent.");
        }

        var changes = await unitOfWork.SaveChangesAsync(cancellationToken);
        if (changes <= 0)
        {
            return ServiceResult.InternalServerError(MemberErrors.MemberNotSaved, "The new invitation could not be saved.");
        }

        return reissued.Data.UserKey;
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "A replacement invitation for a member could not be sent; no invitation was changed.")]
    private static partial void LogAReplacementInvitationForAMember(ILogger logger, Exception exception);
}

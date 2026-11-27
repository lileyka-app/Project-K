using MediatR;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Onboarding;

public sealed record ValidateAccountInvitationTokenQuery(string Token) : IRequest<ServiceResult<AccountInvitationValidationDto>>;

internal sealed class ValidateAccountInvitationTokenQueryHandler : IRequestHandler<ValidateAccountInvitationTokenQuery, ServiceResult<AccountInvitationValidationDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public ValidateAccountInvitationTokenQueryHandler(IUnitOfWork unitOfWork, TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<ServiceResult<AccountInvitationValidationDto>> Handle(ValidateAccountInvitationTokenQuery request, CancellationToken cancellationToken)
    {
        var invitation = await _unitOfWork.AccountInvitations.GetByTokenAsync(request.Token, cancellationToken);

        if (invitation == null || invitation.ExpiresAtUtc < _timeProvider.GetUtcNow().UtcDateTime)
        {
            // The placeholder response carried no information; the message is what the activation
            // page shows, and it was being dropped into CreatedAtActionName.
            return ServiceResult<AccountInvitationValidationDto>.Failure(
                ResultType.NotFound,
                IdentityErrors.InvalidInvitationToken,
                "Invalid or expired invitation token.");
        }

        var entry = await _unitOfWork.WaitlistEntries.GetByKeyAsync(invitation.WaitlistEntryKey, cancellationToken);
        if (entry == null)
        {
            // The placeholder response carried no information; the message is what the activation
            // page shows, and it was being dropped into CreatedAtActionName.
            return ServiceResult<AccountInvitationValidationDto>.Failure(
                ResultType.NotFound,
                IdentityErrors.WaitlistEntryNotFound,
                "Associated waitlist entry not found.");
        }

        return new ServiceResult<AccountInvitationValidationDto>(
            ResultType.Success,
            new AccountInvitationValidationDto(entry.Email, entry.FirstName, entry.LastName, true));
    }
}

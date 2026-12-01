using Microsoft.Extensions.Options;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Options.KurinModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Onboarding;

/// <summary>The numbers a kurin may carry, so the forms can say so before the server refuses.</summary>
public sealed record GetKurinNumberRangeQuery : IRequest<ServiceResult<KurinNumberRangeDto>>;

internal sealed class GetKurinNumberRangeQueryHandler : IRequestHandler<GetKurinNumberRangeQuery, ServiceResult<KurinNumberRangeDto>>
{
    private readonly KurinNumberOptions _numbers;

    public GetKurinNumberRangeQueryHandler(IOptions<KurinNumberOptions> numbers)
    {
        _numbers = numbers.Value;
    }

    public Task<ServiceResult<KurinNumberRangeDto>> Handle(GetKurinNumberRangeQuery request, CancellationToken cancellationToken)
    {
        var range = new KurinNumberRangeDto(KurinNumberOptions.MinNumber, _numbers.MaxNumber);
        return Task.FromResult(new ServiceResult<KurinNumberRangeDto>(ResultType.Success, range));
    }
}

public sealed record GetWaitlistEntriesQuery : IRequest<ServiceResult<IEnumerable<WaitlistEntry>>>;

internal sealed class GetWaitlistEntriesQueryHandler(
    IUnitOfWork unitOfWork)
    : IRequestHandler<GetWaitlistEntriesQuery, ServiceResult<IEnumerable<WaitlistEntry>>>
{
    public async Task<ServiceResult<IEnumerable<WaitlistEntry>>> Handle(GetWaitlistEntriesQuery request, CancellationToken cancellationToken)
    {
        var entries = await unitOfWork.WaitlistEntries.GetAllAsync(cancellationToken);
        return new ServiceResult<IEnumerable<WaitlistEntry>>(ResultType.Success, entries);
    }
}

public sealed record ValidateAccountInvitationTokenQuery(string Token) : IRequest<ServiceResult<AccountInvitationValidationDto>>;

internal sealed class ValidateAccountInvitationTokenQueryHandler(
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<ValidateAccountInvitationTokenQuery, ServiceResult<AccountInvitationValidationDto>>
{
    public async Task<ServiceResult<AccountInvitationValidationDto>> Handle(ValidateAccountInvitationTokenQuery request, CancellationToken cancellationToken)
    {
        var invitation = await unitOfWork.AccountInvitations.GetByTokenAsync(request.Token, cancellationToken);

        if (invitation == null || invitation.ExpiresAtUtc < timeProvider.GetUtcNow().UtcDateTime)
        {
            // The placeholder response carried no information; the message is what the activation
            // page shows, and it was being dropped into CreatedAtActionName.
            return ServiceResult<AccountInvitationValidationDto>.Failure(
                ResultType.NotFound,
                IdentityErrors.InvalidInvitationToken,
                "Invalid or expired invitation token.");
        }

        var entry = await unitOfWork.WaitlistEntries.GetByKeyAsync(invitation.WaitlistEntryKey, cancellationToken);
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

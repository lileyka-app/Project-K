using MediatR;
using Microsoft.Extensions.Options;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;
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

internal sealed class GetWaitlistEntriesQueryHandler : IRequestHandler<GetWaitlistEntriesQuery, ServiceResult<IEnumerable<WaitlistEntry>>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetWaitlistEntriesQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<ServiceResult<IEnumerable<WaitlistEntry>>> Handle(GetWaitlistEntriesQuery request, CancellationToken cancellationToken)
    {
        var entries = await _unitOfWork.WaitlistEntries.GetAllAsync(cancellationToken);
        return new ServiceResult<IEnumerable<WaitlistEntry>>(ResultType.Success, entries);
    }
}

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

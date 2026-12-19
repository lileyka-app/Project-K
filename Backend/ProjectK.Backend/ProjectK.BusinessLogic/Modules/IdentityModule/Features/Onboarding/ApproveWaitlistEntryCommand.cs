using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.BusinessLogic.Shared.Rules;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Contracts.NotificationsModule;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Entities.KraiModule;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Events.KurinModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Options.KraiModule;
using ProjectK.Common.Options.KurinModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Onboarding;

/// <summary>Approves one waitlist entry.</summary>
/// <param name="KraiCode">
/// The край the admin settled on, overriding the applicant's pick. Without it the entry's own край
/// stands, and without that the instance's default.
/// </param>
public sealed record ApproveWaitlistEntryCommand(Guid WaitlistEntryKey, string? KraiCode = null) : IRequest<ServiceResult<WaitlistApprovalDto>>;

internal sealed partial class ApproveWaitlistEntryCommandHandler : IRequestHandler<ApproveWaitlistEntryCommand, ServiceResult<WaitlistApprovalDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAccountProvisioningService _accountProvisioning;
    private readonly IEmailService _emailService;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly KurinNumberOptions _numbers;
    private readonly KraiOptions _krai;
    private readonly IBackendCacheService _cache;
    private readonly ILogger<ApproveWaitlistEntryCommandHandler> _logger;
    private readonly IDomainEventPublisher _events;

    public ApproveWaitlistEntryCommandHandler(
        IUnitOfWork unitOfWork,
        IAccountProvisioningService accountProvisioning,
        IEmailService emailService,
        ICurrentUserContext currentUserContext,
        IOptions<KurinNumberOptions> numbers,
        IOptions<KraiOptions> krai,
        IBackendCacheService cache,
        ILogger<ApproveWaitlistEntryCommandHandler> logger,
        IDomainEventPublisher events)
    {
        _logger = logger;
        _events = events;
        _numbers = numbers.Value;
        _krai = krai.Value;
        _cache = cache;
        _unitOfWork = unitOfWork;
        _accountProvisioning = accountProvisioning;
        _emailService = emailService;
        _currentUserContext = currentUserContext;
    }

    public async Task<ServiceResult<WaitlistApprovalDto>> Handle(ApproveWaitlistEntryCommand request, CancellationToken cancellationToken)
    {
        var entry = await _unitOfWork.WaitlistEntries.GetByKeyAsync(request.WaitlistEntryKey, cancellationToken);
        if (entry == null)
        {
            return ServiceResult.NotFound(IdentityErrors.WaitlistEntryNotFound, "Waitlist entry not found.");
        }

        if (entry.VerificationStatus == WaitlistVerificationStatus.ApprovedForInvitation)
        {
            return ServiceResult.Conflict(IdentityErrors.WaitlistEntryAlreadyApproved, "Waitlist entry is already approved.");
        }

        // The admin's pick wins over the applicant's; an entry from before the form asked has neither,
        // and its kurin opens in the instance's default край.
        var chosenKrai = Krai.NormalizeCode(request.KraiCode);
        if (chosenKrai is not null && !await _unitOfWork.Krais.ExistsAsync(chosenKrai, cancellationToken))
        {
            return ServiceResult.BadRequest(IdentityErrors.KraiNotFound, "There is no such krai.");
        }

        var kraiCode = chosenKrai ?? entry.KraiCode ?? _krai.Default;

        // A leader's kurin opens with the number they claimed, or none when they lead a підготовчий
        // курінь. A claim outside the range (an early form let "0" through) is read the same way:
        // the number is theirs to set later in the kurin's settings.
        int? kurinNumber = null;
        if (entry.IsKurinLeaderCandidate
            && !entry.IsPreparatoryKurin
            && int.TryParse(entry.ClaimedKurinNameOrNumber?.Trim(), out var claimed)
            && _numbers.IsAllowed(claimed))
        {
            kurinNumber = claimed;
            // A number is the kurin's within its край, so it is only taken if this край has it.
            if (await _unitOfWork.Kurins.ExistsAsync(kraiCode, claimed, cancellationToken))
            {
                return ServiceResult.Conflict(IdentityErrors.KurinNumberTaken, "A kurin with this number already exists in this krai.");
            }
        }

        // A senior kurin opens in every гілка it applied for, one kurin with a number in each.
        if (entry.IsKurinLeaderCandidate && entry.IsSeniorKurin)
        {
            foreach (var numbering in entry.ClaimedSeniorBranches)
            {
                if (await _unitOfWork.Kurins.IsNumberTakenAsync(kraiCode, numbering.Branch, numbering.Number!.Value, null, cancellationToken))
                {
                    return ServiceResult.Conflict(IdentityErrors.KurinNumberTaken, "A kurin with this number already exists in this krai.");
                }
            }
        }

        // 2. Create the inactive account and its invitation
        var provisioned = await _accountProvisioning.ProvisionAsync(
            new AccountProvisioningRequestModel(
                entry.Email,
                entry.FirstName,
                entry.LastName,
                entry.WaitlistEntryKey),
            cancellationToken);

        if (provisioned.Type != ResultType.Success || provisioned.Data is null)
        {
            return new ServiceResult.Failure(
                provisioned.Type,
                provisioned.ErrorCode ?? IdentityErrors.UserNotCreated,
                provisioned.ErrorMessage ?? "Failed to create user.");
        }

        // 3. Create Kurin Placeholder if leader candidate
        if (entry.IsKurinLeaderCandidate)
        {
            var kurin = entry.IsSeniorKurin
                ? Kurin.InUlads(entry.ClaimedSeniorBranches)
                : new Kurin(kurinNumber);
            kurin.KraiCode = kraiCode;
            _unitOfWork.Kurins.Create(kurin, cancellationToken);
            await _events.PublishAsync(new KurinCreated(kurin.KurinKey), cancellationToken);

            // The entry remembers which kurin it opened, so activation can seat the founder in it.
            // It used to be written on the account, which then looked like the place it belonged.
            entry.FoundedKurinKey = kurin.KurinKey;
        }

        // 4. Update Waitlist Entry
        entry.KraiCode = kraiCode;
        entry.VerificationStatus = WaitlistVerificationStatus.ApprovedForInvitation;
        entry.ApprovedAtUtc = DateTime.UtcNow;
        entry.ReviewedAtUtc = DateTime.UtcNow;
        entry.ReviewedByUserKey = _currentUserContext.UserId;
        _unitOfWork.WaitlistEntries.Update(entry, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (entry.IsKurinLeaderCandidate)
        {
            _cache.Invalidate(BackendCacheRules.KurinReads);
        }

        // 5. Send Invitation Email. Everything is stored by now, so a letter that does not go is
        // reported, not failed on: a 500 here left the entry approved, and the admin's retry then met
        // «already approved» (409). The letter goes again from the entry («Надіслати ще раз»).
        try
        {
            await _emailService.SendAccountInvitationEmailAsync(entry.Email, provisioned.Data.InvitationToken, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogWaitlistEntryWasApprovedButThe(_logger, exception, entry.WaitlistEntryKey);
            return new WaitlistApprovalDto(provisioned.Data.InvitationKey, InvitationSent: false);
        }

        entry.InvitationSentAtUtc = DateTime.UtcNow;
        _unitOfWork.WaitlistEntries.Update(entry, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new WaitlistApprovalDto(provisioned.Data.InvitationKey, InvitationSent: true);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Waitlist entry {WaitlistEntryKey} was approved, but the invitation letter could not be sent.")]
    private static partial void LogWaitlistEntryWasApprovedButThe(ILogger logger, Exception exception, Guid waitlistEntryKey);
}

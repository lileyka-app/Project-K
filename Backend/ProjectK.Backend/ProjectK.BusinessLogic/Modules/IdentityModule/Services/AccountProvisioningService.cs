using Microsoft.AspNetCore.Identity;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.IdentityModule;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Services;

/// <summary>
/// Issues the pending account an invited person signs in with: the <c>AppUser</c> and the invitation
/// that carries its token. Both ways in go through here — a провід adding a member and an approved
/// waitlist entry — so the account shape and the invitation lifetime are decided once.
/// <para>
/// The account is persisted immediately (Identity writes through its own store); the invitation is
/// only added to the unit of work, so the caller commits it together with the rest of its use case.
/// </para>
/// </summary>
internal interface IAccountProvisioningService
{
    /// <summary>Whether an account can still be issued for this address, and what holds it if not.</summary>
    Task<AccountAvailability> CheckAvailabilityAsync(
        string email,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates the pending account and its invitation. Failure carries the identity store's own
    /// reason, so the caller can decide between reporting it and treating it as a broken invariant.
    /// </summary>
    Task<ServiceResult<AccountProvisioningModel>> ProvisionAsync(
        AccountProvisioningRequestModel request,
        CancellationToken cancellationToken = default);

    /// <summary>The account as it stands now, or <c>null</c> when there is none under this key.</summary>
    Task<AccountSnapshotModel?> FindAsync(
        Guid userKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Issues a fresh invitation for an account nobody has claimed yet, first moving the account to
    /// <paramref name="email"/> when it was opened for another address. Every invitation issued before
    /// is revoked, so a letter that went to a mistyped address stops working. Refuses with
    /// <c>Conflict</c> an account that is already active, or an address someone else holds.
    /// <para>
    /// A new address is persisted immediately; the invitation is only added to the unit of work.
    /// </para>
    /// </summary>
    Task<ServiceResult<AccountProvisioningModel>> ReissueAccountInvitationAsync(
        Guid userKey,
        string email,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Moves an account that is already in use to another address and ends every session it holds.
    /// This is an admin correcting a record, not the owner's own change, so no confirmation letter
    /// is involved. Persisted immediately.
    /// </summary>
    Task<ServiceResult<Guid>> ChangeEmailAsync(
        Guid userKey,
        string email,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The name each account goes by where a person is shown by the account that acted: first and last
    /// name, or the e-mail when the account has neither; nothing is read when no account is asked for.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, string>> GetNamesAsync(IReadOnlyCollection<Guid> userKeys, CancellationToken cancellationToken);
}

/// <inheritdoc />
internal sealed class AccountProvisioningService : IAccountProvisioningService
{
    private readonly UserManager<AppUser> _userManager;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly RefreshTokenInvalidationService _sessions;

    public AccountProvisioningService(
        UserManager<AppUser> userManager,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider,
        ICurrentUserContext currentUserContext,
        RefreshTokenInvalidationService sessions)
    {
        _userManager = userManager;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
        _currentUserContext = currentUserContext;
        _sessions = sessions;
    }

    public async Task<AccountAvailability> CheckAvailabilityAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        if (await _userManager.FindByEmailAsync(email) is not null)
        {
            return AccountAvailability.EmailTaken;
        }

        if (await _unitOfWork.WaitlistEntries.GetByEmailAsync(email, cancellationToken) is not null)
        {
            return AccountAvailability.WaitlistPending;
        }

        return AccountAvailability.Available;
    }

    public async Task<ServiceResult<AccountProvisioningModel>> ProvisionAsync(
        AccountProvisioningRequestModel request,
        CancellationToken cancellationToken = default)
    {
        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            UserName = request.Email,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            OnboardingStatus = OnboardingStatus.PendingActivation
        };

        var created = await _userManager.CreateAsync(user);
        if (!created.Succeeded)
        {
            var errors = string.Join(", ", created.Errors.Select(error => error.Description));
            return ServiceResult<AccountProvisioningModel>.Failure(
                ResultType.BadRequest,
                IdentityErrors.UserNotCreated,
                $"Failed to create user: {errors}");
        }

        var waitlistEntryKey = request.WaitlistEntryKey ?? OpenApprovedWaitlistEntry(request, cancellationToken);

        var invitation = new AccountInvitation
        {
            AccountInvitationKey = Guid.NewGuid(),
            Token = Guid.NewGuid().ToString("N"),
            WaitlistEntryKey = waitlistEntryKey,
            TargetUserKey = user.Id,
            ExpiresAtUtc = _timeProvider.GetUtcNow().UtcDateTime.AddDays(OnboardingRules.InvitationLifetimeDays)
        };

        _unitOfWork.AccountInvitations.Create(invitation, cancellationToken);

        return new ServiceResult<AccountProvisioningModel>(
            ResultType.Success,
            new AccountProvisioningModel(user.Id, invitation.AccountInvitationKey, invitation.Token));
    }

    public async Task<AccountSnapshotModel?> FindAsync(Guid userKey, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userKey.ToString());
        return user is null ? null : new AccountSnapshotModel(user.Id, user.Email ?? string.Empty, user.OnboardingStatus);
    }

    public async Task<ServiceResult<AccountProvisioningModel>> ReissueAccountInvitationAsync(
        Guid userKey,
        string email,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userKey.ToString());
        if (user is null)
        {
            return ServiceResult<AccountProvisioningModel>.Failure(ResultType.NotFound, IdentityErrors.AccountNotFound, "Account not found.");
        }

        if (user.OnboardingStatus != OnboardingStatus.PendingActivation)
        {
            return ServiceResult<AccountProvisioningModel>.Failure(
                ResultType.Conflict, IdentityErrors.AccountNotPending, "The account is already activated; only its owner can change its address.");
        }

        // The queue entry is found by the address the account was opened for, so it is looked up
        // before the account moves and then moved along with it — otherwise the old address would
        // keep holding a place in the queue and a resend by address would never find this person.
        var previousEmail = user.Email ?? string.Empty;
        var entry = await _unitOfWork.WaitlistEntries.GetByEmailAsync(previousEmail, cancellationToken);

        if (!string.Equals(previousEmail, email, StringComparison.OrdinalIgnoreCase))
        {
            if (await CheckAvailabilityAsync(email, cancellationToken) != AccountAvailability.Available)
            {
                return ServiceResult<AccountProvisioningModel>.Failure(
                    ResultType.Conflict, IdentityErrors.EmailTaken, "This email is already used by another account or registration.");
            }

            // Identity saves the whole context here, so this runs before anything else is tracked:
            // the invitation below must still be pending when the caller commits.
            var moved = await MoveAsync(user, email);
            if (!moved.Succeeded)
            {
                return ServiceResult<AccountProvisioningModel>.Failure(
                    ResultType.BadRequest, IdentityErrors.EmailNotChanged, string.Join(", ", moved.Errors.Select(error => error.Description)));
            }
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        Guid entryKey;
        if (entry is null)
        {
            entryKey = OpenApprovedWaitlistEntry(
                new AccountProvisioningRequestModel(email, user.FirstName, user.LastName, null),
                cancellationToken);
        }
        else
        {
            entry.Email = email;
            entry.InvitationSentAtUtc = now;
            _unitOfWork.WaitlistEntries.Update(entry, cancellationToken);
            entryKey = entry.WaitlistEntryKey;
        }

        // Revoked by account, not by entry: older tokens may hang off an entry this one replaced.
        var live = await _unitOfWork.AccountInvitations.GetActiveForTargetUserAsync(user.Id, cancellationToken);
        foreach (var stale in live)
        {
            stale.IsRevoked = true;
            _unitOfWork.AccountInvitations.Update(stale, cancellationToken);
        }

        var invitation = new AccountInvitation
        {
            AccountInvitationKey = Guid.NewGuid(),
            Token = Guid.NewGuid().ToString("N"),
            WaitlistEntryKey = entryKey,
            TargetUserKey = user.Id,
            ExpiresAtUtc = now.AddDays(OnboardingRules.InvitationLifetimeDays)
        };

        _unitOfWork.AccountInvitations.Create(invitation, cancellationToken);

        return new ServiceResult<AccountProvisioningModel>(
            ResultType.Success,
            new AccountProvisioningModel(user.Id, invitation.AccountInvitationKey, invitation.Token));
    }

    public async Task<ServiceResult<Guid>> ChangeEmailAsync(
        Guid userKey,
        string email,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userKey.ToString());
        if (user is null)
        {
            return ServiceResult<Guid>.Failure(ResultType.NotFound, IdentityErrors.AccountNotFound, "Account not found.");
        }

        if (string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            return new ServiceResult<Guid>(ResultType.Success, user.Id);
        }

        var holder = await _userManager.FindByEmailAsync(email);
        if (holder is not null && holder.Id != user.Id)
        {
            return ServiceResult<Guid>.Failure(ResultType.Conflict, IdentityErrors.EmailTaken, "This email is already used by another account.");
        }

        var moved = await MoveAsync(user, email);
        if (!moved.Succeeded)
        {
            return ServiceResult<Guid>.Failure(
                ResultType.BadRequest, IdentityErrors.EmailNotChanged, string.Join(", ", moved.Errors.Select(error => error.Description)));
        }

        // The address is what a password reset goes to, so a session opened under the old one
        // must not outlive the change.
        await _sessions.RevokeRefreshTokenAsync(user, cancellationToken);
        return new ServiceResult<Guid>(ResultType.Success, user.Id);
    }

    /// <summary>The address is also the user name; Identity normalizes both on update.</summary>
    private Task<IdentityResult> MoveAsync(AppUser user, string email)
    {
        user.Email = email;
        user.UserName = email;
        return _userManager.UpdateAsync(user);
    }

    /// <summary>
    /// Records the queue entry an invitation has to hang off for someone who never queued: a провід
    /// added them directly, so the entry is written already approved, by whoever is asking.
    /// </summary>
    private Guid OpenApprovedWaitlistEntry(AccountProvisioningRequestModel request, CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var entry = new WaitlistEntry
        {
            WaitlistEntryKey = Guid.NewGuid(),
            FirstName = request.FirstName,
            LastName = request.LastName,
            Email = request.Email,
            PhoneNumber = request.PhoneNumber ?? string.Empty,
            DateOfBirth = (request.DateOfBirth ?? DateOnly.FromDateTime(now)).ToDateTime(TimeOnly.MinValue),
            IsKurinLeaderCandidate = false,
            Source = WaitlistEntrySource.DirectAdd,
            VerificationStatus = WaitlistVerificationStatus.ApprovedForInvitation,
            RequestedAtUtc = now,
            ReviewedAtUtc = now,
            ApprovedAtUtc = now,
            ReviewedByUserKey = _currentUserContext.UserId,
            InvitationSentAtUtc = now
        };

        _unitOfWork.WaitlistEntries.Create(entry, cancellationToken);
        return entry.WaitlistEntryKey;
    }

    /// <summary>First and last name, or the e-mail when the account has neither; nothing is read when no account is asked for.</summary>
    public async Task<IReadOnlyDictionary<Guid, string>> GetNamesAsync(IReadOnlyCollection<Guid> userKeys, CancellationToken cancellationToken)
    {
        if (userKeys.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        var wanted = userKeys.ToHashSet();
        return (await _unitOfWork.Users.GetAllAsync(cancellationToken))
            .Where(user => wanted.Contains(user.Id))
            .ToDictionary(user => user.Id, user => NameRules.FirstLast(user.FirstName, user.LastName) is { Length: > 0 } name ? name : user.Email ?? string.Empty);
    }
}

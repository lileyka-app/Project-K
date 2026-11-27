using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.IdentityModule;

namespace ProjectK.Common.Contracts.IdentityModule;

public interface IAccountInvitationRepository : IBaseEntityRepository<AccountInvitation>
{
    Task<AccountInvitation?> GetByTokenAsync(string token, CancellationToken cancellationToken = default);
    Task<AccountInvitation?> GetActiveByWaitlistEntryKeyAsync(Guid waitlistEntryKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Every invitation that can still activate the given account, whichever queue entry it hangs
    /// off. A resend has to revoke all of them: an account that collected two live tokens over
    /// several resends must not keep one alive after being handed a third.
    /// </summary>
    Task<IReadOnlyList<AccountInvitation>> GetActiveForTargetUserAsync(Guid targetUserKey, CancellationToken cancellationToken = default);
}

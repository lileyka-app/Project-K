using Microsoft.EntityFrameworkCore;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Infrastructure.Persistence;

namespace ProjectK.Infrastructure.Persistence.Repositories.IdentityModule;

public class AccountInvitationRepository : BaseEntityRepository<AccountInvitation>, IAccountInvitationRepository
{

    public AccountInvitationRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<AccountInvitation?> GetByTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        return await Context.AccountInvitations.FirstOrDefaultAsync(e => e.Token == token && !e.IsRevoked && e.UsedAtUtc == null, cancellationToken);
    }

    public async Task<AccountInvitation?> GetActiveByWaitlistEntryKeyAsync(Guid waitlistEntryKey, CancellationToken cancellationToken = default)
    {
        return await Context.AccountInvitations.FirstOrDefaultAsync(e => e.WaitlistEntryKey == waitlistEntryKey && !e.IsRevoked && e.UsedAtUtc == null, cancellationToken);
    }

    public async Task<IReadOnlyList<AccountInvitation>> GetActiveForTargetUserAsync(Guid targetUserKey, CancellationToken cancellationToken = default)
    {
        // Tracked on purpose: the caller revokes what comes back in the same save.
        return await Context.AccountInvitations
            .Where(e => e.TargetUserKey == targetUserKey && !e.IsRevoked && e.UsedAtUtc == null)
            .ToListAsync(cancellationToken);
    }

}

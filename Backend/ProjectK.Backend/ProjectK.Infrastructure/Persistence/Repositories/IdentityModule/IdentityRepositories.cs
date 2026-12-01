using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Enums.IdentityModule;

namespace ProjectK.Infrastructure.Persistence.Repositories.IdentityModule;

public class AccountInvitationRepository(
    AppDbContext context)
    : BaseEntityRepository<AccountInvitation>(context), IAccountInvitationRepository
{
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

public sealed class AppUserRepository(AppDbContext context) : IAppUserRepository
{
    public async Task<IReadOnlyList<AppUser>> GetAllAsync(CancellationToken cancellationToken = default)
        => await context.Users.AsNoTracking().ToListAsync(cancellationToken);

    public Task<AppUser?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
        => context.Users.FirstOrDefaultAsync(user => user.Email == email, cancellationToken);

    public Task<int> CountActiveAsync(
        IReadOnlyCollection<Guid> userKeys,
        CancellationToken cancellationToken = default)
    {
        if (userKeys.Count == 0)
        {
            return Task.FromResult(0);
        }

        var keys = userKeys.Distinct().ToList();
        return context.Users.CountAsync(
            user => keys.Contains(user.Id) && user.OnboardingStatus == OnboardingStatus.Active,
            cancellationToken);
    }

    public async Task DetachFromKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
    {
        var scoped = await context.Users
            .Where(user => user.ActiveKurinKey == kurinKey)
            .ToListAsync(cancellationToken);

        foreach (var user in scoped)
        {
            user.ActiveKurinKey = null;
        }
    }

    public Task<Guid?> GetActiveKurinKeyAsync(Guid userKey, CancellationToken cancellationToken = default)
        => context.Users
            .AsNoTracking()
            .Where(user => user.Id == userKey)
            .Select(user => user.ActiveKurinKey)
            .FirstOrDefaultAsync(cancellationToken);
}

public class DismissedDutyRepository(
    AppDbContext context)
    : BaseEntityRepository<DismissedDuty>(context), IDismissedDutyRepository
{
    public async Task<IReadOnlyList<DismissedDuty>> GetForUserAsync(Guid userKey, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(d => d.UserKey == userKey)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<DismissedDuty>> GetToChangeAsync(Guid userKey, string? dutyKey, CancellationToken cancellationToken = default)
        => await Set
            .Where(d => d.UserKey == userKey && (dutyKey == null || d.DutyKey == dutyKey))
            .ToListAsync(cancellationToken);
}

public class SystemSettingRepository(
    AppDbContext context)
    : BaseEntityRepository<SystemSetting>(context), ISystemSettingRepository
{
    public override Task<bool> ExistsAsync(Guid entityKey, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("SystemSetting uses a string key, not a Guid.");
    }

    public override Task<SystemSetting?> GetByKeyAsync(Guid entityKey, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("SystemSetting uses a string key, not a Guid.");
    }

    public async Task<SystemSetting?> GetByKeyAsync(string key, CancellationToken token = default)
    {
        return await Context.SystemSettings.FirstOrDefaultAsync(x => x.Key == key, token);
    }

    public async Task<IEnumerable<SystemSetting>> GetAllAsync(CancellationToken cancellationToken = default)
        => await Context.SystemSettings.ToListAsync(cancellationToken);

}

public class UserTileLayoutRepository(
    AppDbContext context)
    : BaseEntityRepository<UserTileLayout>(context), IUserTileLayoutRepository
{
    public override async Task<bool> ExistsAsync(Guid entityKey, CancellationToken cancellationToken = default)
    {
        return await Context.UserTileLayouts
            .AnyAsync(x => x.UserTileLayoutKey == entityKey, cancellationToken);
    }

    public override async Task<UserTileLayout?> GetByKeyAsync(Guid entityKey, CancellationToken cancellationToken = default)
    {
        return await Context.UserTileLayouts
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserTileLayoutKey == entityKey, cancellationToken);
    }

    public async Task<IEnumerable<UserTileLayout>> GetByUserAsync(Guid userKey, CancellationToken cancellationToken = default)
    {
        return await Context.UserTileLayouts
            .AsNoTracking()
            .Where(x => x.UserKey == userKey)
            .ToListAsync(cancellationToken);
    }

    public async Task<UserTileLayout?> GetByBoardAsync(Guid userKey, string boardKey, CancellationToken cancellationToken = default)
    {
        return await Context.UserTileLayouts
            .FirstOrDefaultAsync(x => x.UserKey == userKey && x.BoardKey == boardKey, cancellationToken);
    }

}

public class WaitlistRepository(
    AppDbContext context)
    : BaseEntityRepository<WaitlistEntry>(context), IWaitlistRepository
{
    public async Task<WaitlistEntry?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        return await Context.WaitlistEntries.FirstOrDefaultAsync(e => e.Email == email, cancellationToken);
    }

    public async Task<IEnumerable<WaitlistEntry>> GetAllAsync(CancellationToken cancellationToken = default)
        => await Context.WaitlistEntries.OrderByDescending(e => e.RequestedAtUtc).ToListAsync(cancellationToken);

}

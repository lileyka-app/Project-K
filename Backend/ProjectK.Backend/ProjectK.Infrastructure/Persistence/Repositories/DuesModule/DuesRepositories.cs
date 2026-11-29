using Microsoft.EntityFrameworkCore;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Entities.DuesModule;
using ProjectK.Infrastructure.Persistence;

namespace ProjectK.Infrastructure.Persistence.Repositories.DuesModule;

public class DuesChargeRepository : BaseEntityRepository<DuesCharge>, IDuesChargeRepository
{
    public DuesChargeRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<DuesCharge>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(e => e.KurinKey == kurinKey)
            .OrderBy(e => e.Quarter)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<DuesCharge>> GetForMembershipsAsync(IReadOnlyCollection<Guid> membershipKeys, CancellationToken cancellationToken = default)
        => membershipKeys.Count == 0
            ? []
            : await Set
                .AsNoTracking()
                .Where(c => membershipKeys.Contains(c.MembershipKey))
                .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<DuesCharge>> GetTrackedFromQuarterAsync(Guid kurinKey, int fromQuarter, CancellationToken cancellationToken = default)
        => await Set
            .Where(c => c.KurinKey == kurinKey && c.Quarter >= fromQuarter)
            .ToListAsync(cancellationToken);

    public async Task DeleteForMembershipsAsync(IReadOnlyCollection<Guid> membershipKeys, CancellationToken cancellationToken = default)
    {
        if (membershipKeys.Count == 0)
        {
            return;
        }

        Set.RemoveRange(await Set.Where(c => membershipKeys.Contains(c.MembershipKey)).ToListAsync(cancellationToken));
    }

    public async Task DeleteFromQuarterAsync(Guid membershipKey, int fromQuarter, CancellationToken cancellationToken = default)
        => Set.RemoveRange(await Set
            .Where(c => c.MembershipKey == membershipKey && c.Quarter >= fromQuarter)
            .ToListAsync(cancellationToken));
}

public class DuesConcessionGrantRepository : BaseEntityRepository<DuesConcessionGrant>, IDuesConcessionGrantRepository
{
    public DuesConcessionGrantRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<DuesConcessionGrant>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(e => e.KurinKey == kurinKey)
            .OrderBy(e => e.FromQuarter).ThenBy(e => e.CreatedDate)
            .ToListAsync(cancellationToken);

    public Task<DuesConcessionGrant?> GetForUpdateAsync(Guid grantKey, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(e => e.DuesConcessionGrantKey == grantKey, cancellationToken);

    public async Task DeleteForMembershipsAsync(IReadOnlyCollection<Guid> membershipKeys, CancellationToken cancellationToken = default)
    {
        if (membershipKeys.Count == 0)
        {
            return;
        }

        Set.RemoveRange(await Set.Where(c => membershipKeys.Contains(c.MembershipKey)).ToListAsync(cancellationToken));
    }
}

public class DuesConcessionRepository : BaseEntityRepository<DuesConcession>, IDuesConcessionRepository
{
    public DuesConcessionRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<DuesConcession>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(e => e.KurinKey == kurinKey)
            .OrderBy(e => e.FromQuarter).ThenBy(e => e.CreatedDate)
            .ToListAsync(cancellationToken);

    public async Task DeleteForMembershipsAsync(IReadOnlyCollection<Guid> membershipKeys, CancellationToken cancellationToken = default)
    {
        if (membershipKeys.Count == 0)
        {
            return;
        }

        Set.RemoveRange(await Set.Where(c => membershipKeys.Contains(c.MembershipKey)).ToListAsync(cancellationToken));
    }
}

public class DuesEntryRepository : BaseEntityRepository<DuesEntry>, IDuesEntryRepository
{
    public DuesEntryRepository(AppDbContext context) : base(context)
    {
    }

    /// <summary>Tracked, with its trail, so a change and its event are written together.</summary>
    public override Task<DuesEntry?> GetByKeyAsync(Guid entityKey, CancellationToken cancellationToken = default)
        => Set
            .Include(e => e.History)
            .FirstOrDefaultAsync(e => e.DuesEntryKey == entityKey, cancellationToken);

    public async Task<IReadOnlyList<DuesEntry>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(e => e.KurinKey == kurinKey && e.DeletedAtUtc == null)
            .OrderBy(e => e.OccurredOn)
            .ThenBy(e => e.CreatedDate)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<DuesEntry>> GetForMembershipsAsync(IReadOnlyCollection<Guid> membershipKeys, CancellationToken cancellationToken = default)
        => membershipKeys.Count == 0
            ? []
            : await Set
                .Include(e => e.History)
                .Where(e => e.MembershipKey != null && membershipKeys.Contains(e.MembershipKey.Value) && e.DeletedAtUtc == null)
                .ToListAsync(cancellationToken);

    /// <summary>Money is never removed: deleting is a mark, made by the handler.</summary>
    public override void Delete(DuesEntry entity, CancellationToken cancellationToken = default)
        => throw new InvalidOperationException("Dues entries are marked deleted, never removed.");
}

public class GroupDuesRateRepository : BaseEntityRepository<GroupDuesRate>, IGroupDuesRateRepository
{
    public GroupDuesRateRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<GroupDuesRate>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(e => e.KurinKey == kurinKey)
            .OrderBy(e => e.FromQuarter)
            .ToListAsync(cancellationToken);
}

public class KurinDuesRateRepository : BaseEntityRepository<KurinDuesRate>, IKurinDuesRateRepository
{
    public KurinDuesRateRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<KurinDuesRate>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(e => e.KurinKey == kurinKey)
            .OrderBy(e => e.FromQuarter)
            .ToListAsync(cancellationToken);
}

public class KurinDuesSettingsRepository : BaseEntityRepository<KurinDuesSettings>, IKurinDuesSettingsRepository
{
    public KurinDuesSettingsRepository(AppDbContext context) : base(context)
    {
    }

    public Task<KurinDuesSettings?> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(e => e.KurinKey == kurinKey, cancellationToken);
}

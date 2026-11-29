using Microsoft.EntityFrameworkCore;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Entities.KurinModule.Planning;
using ProjectK.Common.Entities.KurinModule.Tags;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Infrastructure.Persistence;

namespace ProjectK.Infrastructure.Persistence.Repositories.KurinModule;

public class GroupRepository : BaseEntityRepository<Group>, IGroupRepository
{
    public GroupRepository(AppDbContext context) : base(context)
    {
    }

    public override void Create(Group group, CancellationToken cancellationToken = default)
    {
        Context.Groups.Add(group);
    }

    public override void Delete(Group group, CancellationToken cancellationToken = default)
    {
        Context.Groups.Remove(group);
    }

    public override async Task<Group?> GetByKeyAsync(Guid entityKey, CancellationToken cancellationToken = default)
    {
        return await Context.Groups.Include(g => g.Kurin).FirstOrDefaultAsync(e => e.GroupKey == entityKey, cancellationToken);
    }

    public async Task<IEnumerable<Group>> GetAllAsync(Guid kurinKey, CancellationToken token = default)
    {
        return await Context.Groups.Where(g => g.KurinKey == kurinKey).Include(g => g.Kurin).AsNoTracking().ToListAsync(token);
    }

    public async Task<IReadOnlyList<Group>> GetByKeysIncludingDissolvedAsync(IReadOnlyCollection<Guid> groupKeys, CancellationToken cancellationToken = default)
    {
        if (groupKeys.Count == 0)
        {
            return [];
        }

        return await Context.Groups.IgnoreQueryFilters()
            .Where(g => groupKeys.Contains(g.GroupKey))
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public override void Update(Group group, CancellationToken cancellationToken = default)
    {
        Context.Groups.Update(group);
    }
}

public class KurinCardSharingRepository : BaseEntityRepository<KurinCardSharing>, IKurinCardSharingRepository
{
    public KurinCardSharingRepository(AppDbContext context) : base(context)
    {
    }

    public Task<KurinCardSharing?> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(e => e.KurinKey == kurinKey, cancellationToken);

    public async Task<IReadOnlyCollection<KurinCardSharing>> GetForKurinsAsync(IReadOnlyCollection<Guid> kurinKeys, CancellationToken cancellationToken = default)
        => await Set.AsNoTracking().Where(e => kurinKeys.Contains(e.KurinKey)).ToListAsync(cancellationToken);
}

public class KurinRepository : BaseEntityRepository<Kurin>, IKurinRepository
{
    public KurinRepository(AppDbContext context) : base(context)
    {
    }

    public override void Create(Kurin kurin, CancellationToken cancellationToken = default)
    {
        Context.Kurins.Add(kurin);
    }

    public override void Delete(Kurin kurin, CancellationToken cancellationToken = default)
    {
        Context.Kurins.Remove(kurin);
    }

    public override async Task<Kurin?> GetByKeyAsync(Guid entityKey, CancellationToken cancellationToken = default)
    {
        return await Context.Kurins.FirstOrDefaultAsync(k => k.KurinKey == entityKey, cancellationToken);
    }

    public async Task<Kurin?> GetByNumberAsync(string kraiCode, int number, CancellationToken token = default, Ulad branch = Ulad.UPYu)
    {
        return await Context.Kurins.FirstOrDefaultAsync(
            k => k.KraiCode == kraiCode && k.Branches.Any(b => b.Branch == branch && b.Number == number),
            token);
    }

    public async Task<IEnumerable<Kurin>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await Context.Kurins.ToListAsync(cancellationToken);
    }

    public Task<bool> ExistsAsync(string kraiCode, int number, CancellationToken token = default)
        => IsNumberTakenAsync(kraiCode, Ulad.UPYu, number, null, token);

    public async Task<bool> IsNumberTakenAsync(string kraiCode, Ulad branch, int number, Guid? exceptKurinKey = null, CancellationToken token = default)
    {
        return await Context.Kurins.AnyAsync(
            k => k.KraiCode == kraiCode
                 && k.KurinKey != exceptKurinKey
                 && k.Branches.Any(b => b.Branch == branch && b.Number == number),
            token);
    }

    public async Task<IReadOnlyList<Kurin>> GetInKraiAsync(string kraiCode, CancellationToken token = default)
    {
        return await Context.Kurins
            .AsNoTracking()
            .Where(k => k.KraiCode == kraiCode)
            .OrderBy(k => k.Number == null)
            .ThenBy(k => k.Number)
            .ToListAsync(token);
    }

    public override void Update(Kurin kurin, CancellationToken cancellationToken = default)
    {
        Context.Kurins.Update(kurin);
    }
}

public class KurinTagRepository : BaseEntityRepository<KurinTag>, IKurinTagRepository
{
    public KurinTagRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<KurinTag>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        await Context.KurinTags
            .Where(t => t.KurinKey == kurinKey)
            .OrderBy(t => t.Name)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

    public Task<KurinTag?> GetWithMembersAsync(Guid kurinTagKey, CancellationToken cancellationToken = default) =>
        Context.KurinTags
            .Include(t => t.Members)
            .FirstOrDefaultAsync(t => t.KurinTagKey == kurinTagKey, cancellationToken);

    public Task<bool> NameTakenAsync(Guid kurinKey, string name, Guid? exceptKurinTagKey, CancellationToken cancellationToken = default) =>
        Context.KurinTags.AnyAsync(
            t => t.KurinKey == kurinKey
                && t.Name == name
                && (exceptKurinTagKey == null || t.KurinTagKey != exceptKurinTagKey),
            cancellationToken);

    // Leaving a kurin keeps a person's tags for a return, but whoever is not in it now carries nothing
    // there: no tag count, roster or «кожному окремо» target may wait on them.
    private IQueryable<MemberTag> CurrentCarriers =>
        Context.MemberTags.Where(a => Context.Memberships.Any(m =>
            m.MemberKey == a.MemberKey && m.KurinKey == a.Tag!.KurinKey && m.LeftAtUtc == null));

    public async Task<IReadOnlyList<MemberTag>> GetAssignmentsAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        await CurrentCarriers
            .Where(a => a.Tag!.KurinKey == kurinKey)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<MemberTag>> GetAssignmentsAsync(
        Guid kurinKey,
        IReadOnlyCollection<Guid> memberKeys,
        CancellationToken cancellationToken = default) =>
        await CurrentCarriers
            .Where(a => a.Tag!.KurinKey == kurinKey && memberKeys.Contains(a.MemberKey))
            .AsNoTracking()
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<MemberTag>> GetTrackedForMemberAsync(Guid kurinKey, Guid memberKey, CancellationToken cancellationToken = default) =>
        await Context.MemberTags
            .Where(a => a.MemberKey == memberKey && a.Tag!.KurinKey == kurinKey)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, int>> CountPerMemberAsync(
        Guid kurinKey,
        IReadOnlyCollection<Guid> memberKeys,
        CancellationToken cancellationToken = default) =>
        await CurrentCarriers
            .Where(a => a.Tag!.KurinKey == kurinKey && memberKeys.Contains(a.MemberKey))
            .GroupBy(a => a.MemberKey)
            .Select(g => new { MemberKey = g.Key, Count = g.Count() })
            .ToDictionaryAsync(row => row.MemberKey, row => row.Count, cancellationToken);

    public async Task<IReadOnlyList<Guid>> GetMemberKeysAsync(Guid kurinTagKey, CancellationToken cancellationToken = default) =>
        await CurrentCarriers
            .Where(a => a.KurinTagKey == kurinTagKey)
            .Select(a => a.MemberKey)
            .ToListAsync(cancellationToken);

    public async Task HoldMembersAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default)
    {
        // An application lock per person, owned by the transaction; taken in key order so two holders
        // of overlapping sets cannot wait on each other. Other providers (tests) have no such lock.
        if (!Context.Database.IsSqlServer())
        {
            return;
        }

        foreach (var memberKey in memberKeys.Distinct().Order())
        {
            var resource = $"member-tags:{memberKey}";
            await Context.Database.ExecuteSqlInterpolatedAsync(
                $"EXEC sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000",
                cancellationToken);
        }
    }

    public void AddAssignment(MemberTag assignment) => Context.MemberTags.Add(assignment);

    public void RemoveAssignment(MemberTag assignment) => Context.MemberTags.Remove(assignment);

    public Task<KurinTagSettings?> GetSettingsAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        Context.KurinTagSettings.FirstOrDefaultAsync(s => s.KurinKey == kurinKey, cancellationToken);

    public void AddSettings(KurinTagSettings settings) => Context.KurinTagSettings.Add(settings);
}

public class MembershipTransferRepository : BaseEntityRepository<MembershipTransfer>, IMembershipTransferRepository
{
    public MembershipTransferRepository(AppDbContext context) : base(context)
    {
    }

    public Task<MembershipTransfer?> GetAsync(Guid membershipRequestKey, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(r => r.MembershipTransferKey == membershipRequestKey, cancellationToken);

    public async Task<IReadOnlyList<MembershipTransfer>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(r => r.FromKurinKey == kurinKey || r.ToKurinKey == kurinKey)
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<MembershipTransfer>> GetPendingAsync(Guid memberKey, Guid toKurinKey, CancellationToken cancellationToken = default)
        => await Set
            .Where(r => r.MemberKey == memberKey && r.ToKurinKey == toKurinKey && r.Status == MembershipTransferStatus.Pending)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<MembershipTransfer>> GetOpenForMemberAsync(Guid memberKey, DateTime nowUtc, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(r => r.MemberKey == memberKey && r.FromKurinKey == null && r.Status == MembershipTransferStatus.Pending && r.ExpiresAtUtc > nowUtc)
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(cancellationToken);

    public Task<int> CountOpenToAnswerAsync(Guid fromKurinKey, DateTime nowUtc, CancellationToken cancellationToken = default)
        => Set.CountAsync(
            r => r.FromKurinKey == fromKurinKey && r.Status == MembershipTransferStatus.Pending && r.ExpiresAtUtc > nowUtc,
            cancellationToken);

    public async Task<IReadOnlyList<MembershipTransfer>> GetPendingFromAsync(Guid memberKey, Guid fromKurinKey, CancellationToken cancellationToken = default)
        => await Set
            .Where(r => r.MemberKey == memberKey && r.FromKurinKey == fromKurinKey && r.Status == MembershipTransferStatus.Pending)
            .ToListAsync(cancellationToken);
}

public class PlanningSessionRepository : BaseEntityRepository<PlanningSession>, IPlanningSessionRepository
{
    public PlanningSessionRepository(AppDbContext context) : base(context)
    {
    }

    public override async Task<bool> ExistsAsync(Guid entityKey, CancellationToken cancellationToken = default)
    {
        return await Context.PlanningSessions.AnyAsync(ps => ps.PlanningSessionKey == entityKey, cancellationToken);
    }

    public override async Task<PlanningSession?> GetByKeyAsync(Guid entityKey, CancellationToken cancellationToken = default)
    {
        return await Context.PlanningSessions.FirstOrDefaultAsync(ps => ps.PlanningSessionKey == entityKey, cancellationToken);
    }

    public async Task<PlanningSession?> GetByKeyWithDetailsAsync(Guid entityKey, CancellationToken cancellationToken = default)
    {
        return await Context.PlanningSessions
                             .Include(ps => ps.Participants)
                                .ThenInclude(p => p.BusyRanges)
                             .FirstOrDefaultAsync(ps => ps.PlanningSessionKey == entityKey, cancellationToken);
    }

    public async Task<IEnumerable<PlanningSession>> GetAllByKurinKeyAsync(Guid kurinKey, CancellationToken cancellationToken = default)
    {
        return await Context.PlanningSessions
                             .Where(ps => ps.KurinKey == kurinKey)
                             .AsNoTracking()
                             .ToListAsync(cancellationToken);
    }
}

public class UladChangeRepository : BaseEntityRepository<UladChange>, IUladChangeRepository
{
    public UladChangeRepository(AppDbContext context) : base(context)
    {
    }

    public Task<UladChange?> GetPendingForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => Context.UladChanges
            .FirstOrDefaultAsync(r => r.KurinKey == kurinKey && r.Status == UladChangeStatus.Pending, cancellationToken);

    public async Task<bool> TrySettleAsync(Guid requestKey, UladChangeStatus status, Guid? reviewedByUserKey, DateTime reviewedAtUtc, CancellationToken cancellationToken = default)
        => await Context.UladChanges
            .Where(r => r.UladChangeKey == requestKey && r.Status == UladChangeStatus.Pending)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(r => r.Status, status)
                    .SetProperty(r => r.ReviewedByUserKey, reviewedByUserKey)
                    .SetProperty(r => r.ReviewedAtUtc, reviewedAtUtc),
                cancellationToken) == 1;

    public async Task<IReadOnlyList<UladChange>> GetInboxAsync(int settledShown, CancellationToken cancellationToken = default)
    {
        var pending = await Context.UladChanges
            .AsNoTracking()
            .Where(r => r.Status == UladChangeStatus.Pending)
            .ToListAsync(cancellationToken);
        var settled = await Context.UladChanges
            .AsNoTracking()
            .Where(r => r.Status != UladChangeStatus.Pending)
            .OrderByDescending(r => r.RequestedAtUtc)
            .Take(settledShown)
            .ToListAsync(cancellationToken);

        return [.. pending.Concat(settled).OrderByDescending(r => r.RequestedAtUtc)];
    }
}

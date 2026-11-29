using Microsoft.EntityFrameworkCore;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Infrastructure.Persistence;

namespace ProjectK.Infrastructure.Persistence.Repositories.KurinModule;

public class LeadershipRepository : ILeadershipRepository
{
    private readonly AppDbContext _context;
    public LeadershipRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Leadership?> GetByKeyAsync(Guid leadershipKey, CancellationToken cancellationToken = default)
    {
        return await _context.Leaderships
                             .Include(l => l.LeadershipHistories)
                             .FirstOrDefaultAsync(l => l.LeadershipKey == leadershipKey, cancellationToken);
    }

    public async Task<IEnumerable<Leadership>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Leaderships
                             .Include(l => l.LeadershipHistories)
                             .AsNoTracking()
                             .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Leadership>> GetAllByTypeAsync(LeadershipType type, Guid entityKey, CancellationToken cancellationToken = default)
    {
        return await _context.Leaderships
                             .Where(l =>
                                l.Type == type &&
                                (
                                    (type == LeadershipType.Kurin || type == LeadershipType.KV)
                                    && l.KurinKey == entityKey
                                )
                                ||
                                (
                                    type == LeadershipType.Group
                                    && l.GroupKey == entityKey
                                )
                             )
                             .Include(l => l.LeadershipHistories)
                             .AsNoTracking()
                             .ToListAsync(cancellationToken);
    }

    public void Add(Leadership leadership, CancellationToken cancellationToken = default)
    {
        _context.Leaderships.AddAsync(leadership, cancellationToken);
    }

    public void Update(Leadership leadership, CancellationToken cancellationToken = default)
    {
        _context.Leaderships.Update(leadership);
    }

    /// <summary>
    /// Loaded tracked and without its history, unlike <see cref="GetAllByTypeAsync"/>: that one
    /// reads <c>AsNoTracking</c> with the members attached, and re-attaching that graph for a
    /// delete would put a second copy of an already-tracked member in front of EF.
    /// </summary>
    public async Task<IReadOnlyList<Guid>> DeleteForGroupAsync(Guid groupKey, CancellationToken cancellationToken = default)
    {
        var leaderships = await _context.Leaderships
            .Where(leadership => leadership.GroupKey == groupKey)
            .ToListAsync(cancellationToken);

        _context.Leaderships.RemoveRange(leaderships);

        return leaderships.Select(leadership => leadership.LeadershipKey).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Guid>> CloseForGroupAsync(Guid groupKey, DateOnly on, CancellationToken cancellationToken = default)
    {
        var leaderships = await _context.Leaderships
            .Where(leadership => leadership.GroupKey == groupKey)
            .Include(leadership => leadership.LeadershipHistories.Where(history => history.EndDate == null))
            .ToListAsync(cancellationToken);

        foreach (var leadership in leaderships)
        {
            leadership.EndDate ??= on;
            foreach (var history in leadership.LeadershipHistories)
            {
                history.EndDate = on;
            }
        }

        return leaderships.Select(leadership => leadership.LeadershipKey).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Guid>> DeleteForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
    {
        // Dissolved гуртки too: their провід is still there and would refuse the kurin's delete.
        var groupKeys = await _context.Groups
            .IgnoreQueryFilters()
            .Where(group => group.KurinKey == kurinKey)
            .Select(group => group.GroupKey)
            .ToListAsync(cancellationToken);

        var leaderships = await _context.Leaderships
            .Where(leadership => leadership.KurinKey == kurinKey
                || (leadership.GroupKey != null && groupKeys.Contains(leadership.GroupKey.Value)))
            .ToListAsync(cancellationToken);

        _context.Leaderships.RemoveRange(leaderships);

        return leaderships.Select(leadership => leadership.LeadershipKey).ToList();
    }

    public async Task<IEnumerable<Office>> GetOfficesAsync(Guid leadershipKey, CancellationToken cancellationToken = default)
    {
        return await _context.Offices
                             .Where(h => h.LeadershipKey == leadershipKey)
                             .AsNoTracking()
                             .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Office>> GetHistoriesForMemberAsync(Guid memberKey, CancellationToken cancellationToken = default)
        => await _context.Offices
            .AsNoTracking()
            .Include(h => h.Leadership)
            .Where(h => h.MemberKey == memberKey)
            .ToListAsync(cancellationToken);

    public void OfficesRemoveRange(IEnumerable<Office> histories)
    {
        _context.Offices.RemoveRange(histories);
    }

    public async Task<IReadOnlyList<OfficeModel>> GetActiveOfficesForMemberAsync(Guid memberKey, CancellationToken cancellationToken = default)
    {
        return await _context.Offices
                             .Where(h => h.MemberKey == memberKey && h.EndDate == null)
                             .Join(_context.Leaderships,
                                   h => h.LeadershipKey,
                                   l => l.LeadershipKey,
                                   (h, l) => new OfficeModel(l.Type, h.Role))
                             .Distinct()
                             .AsNoTracking()
                             .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OfficeModel>> GetActiveOfficesForAccountInKurinAsync(
        Guid userKey,
        Guid kurinKey,
        CancellationToken cancellationToken = default)
    {
        var belongsHere = _context.Memberships
            .Where(ms => ms.UserKey == userKey && ms.KurinKey == kurinKey && ms.LeftAtUtc == null);

        // An office belongs to a провід, and a провід to this kurin either directly or through
        // one of its гуртки. Both have to be allowed for, or every гуртковий office falls out.
        var officesOfThisKurin = _context.Leaderships
            .Where(l => l.EndDate == null
                && (l.KurinKey == kurinKey
                    || _context.Groups.Any(g => g.GroupKey == l.GroupKey && g.KurinKey == kurinKey)));

        return await (from ms in belongsHere
                      join history in _context.Offices.Where(h => h.EndDate == null)
                          on ms.MemberKey equals history.MemberKey
                      join office in officesOfThisKurin
                          on history.LeadershipKey equals office.LeadershipKey
                      select new OfficeModel(office.Type, history.Role))
            .Distinct()
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> GetActiveOfficeMemberKeysAsync(
        IReadOnlyCollection<OfficeRole> roles,
        Guid? kurinKey = null,
        Guid? groupKey = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Offices
                            .Where(h => h.EndDate == null && roles.Contains(h.Role))
                            .Join(_context.Leaderships,
                                  h => h.LeadershipKey,
                                  l => l.LeadershipKey,
                                  (h, l) => new { h.MemberKey, l.KurinKey, l.GroupKey });

        if (kurinKey.HasValue)
        {
            query = query.Where(x => x.KurinKey == kurinKey.Value);
        }

        if (groupKey.HasValue)
        {
            query = query.Where(x => x.GroupKey == groupKey.Value);
        }

        return await query
                     .Select(x => x.MemberKey)
                     .Distinct()
                     .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MemberLookupRowModel>> GetOfficeHoldersAsync(
        Guid kurinKey,
        LeadershipType type,
        CancellationToken cancellationToken = default)
    {
        var rows = await _context.Offices
                                 .Where(h => h.EndDate == null)
                                 .Join(_context.Leaderships.Where(l => l.Type == type && l.KurinKey == kurinKey),
                                       h => h.LeadershipKey,
                                       l => l.LeadershipKey,
                                       (h, l) => h)
                                 .Join(_context.Members,
                                       h => h.MemberKey,
                                       m => m.MemberKey,
                                       (h, m) => new { m.MemberKey, m.UserKey, m.FirstName, m.MiddleName, m.LastName, m.ProfilePhotoBlobName, h.Role })
                                 .AsNoTracking()
                                 .ToListAsync(cancellationToken);

        return rows
            .Select(r => new MemberLookupRowModel(
                r.MemberKey,
                r.UserKey,
                r.FirstName,
                r.MiddleName,
                r.LastName,
                r.ProfilePhotoBlobName,
                new OfficeModel(type, r.Role)))
            .ToList();
    }

    public async Task<IReadOnlyList<LeadershipRefModel>> GetLeadershipRefsForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
    {
        var groupKeys = await _context.Groups
            .Where(g => g.KurinKey == kurinKey)
            .Select(g => g.GroupKey)
            .ToListAsync(cancellationToken);

        return await _context.Leaderships
            .Where(l => l.KurinKey == kurinKey || (l.GroupKey != null && groupKeys.Contains(l.GroupKey.Value)))
            .Select(l => new LeadershipRefModel(l.LeadershipKey, l.Type, l.GroupKey))
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> GetActiveMemberUserKeysForLeadershipAsync(Guid leadershipKey, CancellationToken cancellationToken = default)
    {
        return await _context.Offices
            .Where(h => h.LeadershipKey == leadershipKey && h.EndDate == null)
            .Join(_context.Members, h => h.MemberKey, m => m.MemberKey, (h, m) => m.UserKey)
            .Where(userKey => userKey != null)
            .Select(userKey => userKey!.Value)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> GetActiveMemberKeysForLeadershipAsync(Guid leadershipKey, CancellationToken cancellationToken = default)
    {
        return await _context.Offices
            .Where(h => h.LeadershipKey == leadershipKey && h.EndDate == null)
            .Select(h => h.MemberKey)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> GetActiveLeadershipKeysForMemberAsync(Guid memberKey, CancellationToken cancellationToken = default)
    {
        return await _context.Offices
            .Where(h => h.MemberKey == memberKey && h.EndDate == null)
            .Select(h => h.LeadershipKey)
            .Distinct()
            .ToListAsync(cancellationToken);
    }
}

public class MentorAssignmentRepository : BaseEntityRepository<MentorAssignment>, IMentorAssignmentRepository
{

    public MentorAssignmentRepository(AppDbContext context) : base(context)
    {
    }

    public override async Task<bool> ExistsAsync(Guid entityKey, CancellationToken cancellationToken = default)
    {
        return await Context.MentorAssignments.AnyAsync(ma => ma.MentorAssignmentKey == entityKey, cancellationToken);
    }

    public async Task<IEnumerable<MentorAssignment>> GetByGroupKeyAsync(Guid groupKey, CancellationToken cancellationToken = default)
    {
        return await Context.MentorAssignments
            .Where(ma => ma.GroupKey == groupKey)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<MentorAssignment>> GetByKurinKeyAsync(Guid kurinKey, CancellationToken cancellationToken = default)
    {
        return await Context.MentorAssignments
            .Where(ma => Context.Groups.Any(group => group.GroupKey == ma.GroupKey && group.KurinKey == kurinKey))
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<GroupRefDto>> GetActiveGroupsAsync(Guid mentorUserKey, Guid kurinKey, CancellationToken cancellationToken = default)
    {
        // A record cannot be translated under Distinct/OrderBy, so the pair is read flat and wrapped after.
        var groups = await Context.MentorAssignments
            .Join(Context.Groups, ma => ma.GroupKey, group => group.GroupKey, (ma, group) => new { ma, group })
            .Where(pair => pair.ma.MentorUserKey == mentorUserKey && pair.ma.RevokedAtUtc == null && pair.group.KurinKey == kurinKey)
            .Select(pair => new { pair.ma.GroupKey, pair.group.Name })
            .Distinct()
            .OrderBy(group => group.Name)
            .ToListAsync(cancellationToken);
        return groups.Select(group => new GroupRefDto(group.GroupKey, group.Name)).ToList();
    }

    public Task<bool> HasActiveInKurinAsync(Guid mentorUserKey, Guid kurinKey, CancellationToken cancellationToken = default)
        => (from assignment in Context.MentorAssignments
            join assigned in Context.Groups on assignment.GroupKey equals assigned.GroupKey
            where assignment.MentorUserKey == mentorUserKey
                && assignment.RevokedAtUtc == null
                && assigned.KurinKey == kurinKey
            select assignment)
            .AnyAsync(cancellationToken);

    public async Task<IReadOnlyList<MemberLookupRowModel>> GetActiveMentorsInKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
    {
        var mentors = await (from assignment in Context.MentorAssignments
                             join assigned in Context.Groups on assignment.GroupKey equals assigned.GroupKey
                             join member in Context.Members on assignment.MentorUserKey equals member.UserKey
                             where assignment.RevokedAtUtc == null && assigned.KurinKey == kurinKey
                             select new { member.MemberKey, member.UserKey, member.FirstName, member.MiddleName, member.LastName, member.ProfilePhotoBlobName })
            .Distinct()
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return mentors
            .Select(mentor => new MemberLookupRowModel(
                mentor.MemberKey,
                mentor.UserKey,
                mentor.FirstName,
                mentor.MiddleName,
                mentor.LastName,
                mentor.ProfilePhotoBlobName,
                null))
            .ToList();
    }

    public override async Task<MentorAssignment?> GetByKeyAsync(Guid entityKey, CancellationToken cancellationToken = default)
    {
        return await Context.MentorAssignments
            .FirstOrDefaultAsync(ma => ma.MentorAssignmentKey == entityKey, cancellationToken);
    }

    public async Task<IEnumerable<MentorAssignment>> GetByMentorUserKeyAsync(Guid mentorUserKey, CancellationToken cancellationToken = default)
    {
        return await Context.MentorAssignments
            .Where(ma => ma.MentorUserKey == mentorUserKey)
            .ToListAsync(cancellationToken);
    }

    public async Task<MentorAssignment?> GetSpecificAssignmentAsync(Guid mentorUserKey, Guid groupKey, CancellationToken cancellationToken = default)
    {
        return await Context.MentorAssignments
            .Where(ma => ma.MentorUserKey == mentorUserKey && ma.GroupKey == groupKey)
            .OrderBy(ma => ma.RevokedAtUtc == null ? 0 : 1)
            .ThenByDescending(ma => ma.RevokedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
    }

}

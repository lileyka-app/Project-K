using Microsoft.EntityFrameworkCore;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Infrastructure.Persistence;

namespace ProjectK.Infrastructure.Persistence.Repositories.IdentityModule;

public class ResourceScopeRepository : IResourceScopeRepository
{
    private readonly AppDbContext _context;

    public ResourceScopeRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<ResourceScopeModel?> GetScopeAsync(
        ResourceType resourceType,
        Guid resourceKey,
        Guid inKurinKey,
        CancellationToken cancellationToken = default)
    {
        return resourceType switch
        {
            // A person is in scope through their membership, not through their record. That is
            // what keeps the access decision independent of the member module — and what makes
            // a Виховник in one kurin an ordinary member in another.
            ResourceType.Member => await MembershipScopeAsync(resourceKey, inKurinKey, cancellationToken),

            // A person's data is keyed by the person and reaches as far as they do.
            ResourceType.MemberContacts or ResourceType.MemberBirthDate or ResourceType.MemberBirthday
                or ResourceType.MemberAddress or ResourceType.MemberParents or ResourceType.MemberExtras
                => await MembershipScopeAsync(resourceKey, inKurinKey, cancellationToken),

            ResourceType.KurinJournal => await GetJournalScopeAsync(resourceKey, cancellationToken),

            // A tag is the kurin's; addressed by its own key when an agenda item is aimed at it.
            ResourceType.MemberTag => await _context.KurinTags
                .Where(t => t.KurinTagKey == resourceKey)
                .Select(t => new ResourceScopeModel(t.KurinKey, null, null))
                .FirstOrDefaultAsync(cancellationToken),

            ResourceType.Group => await _context.Groups
                .Where(g => g.GroupKey == resourceKey)
                .Select(g => new ResourceScopeModel(g.KurinKey, g.GroupKey, null))
                .FirstOrDefaultAsync(cancellationToken),

            ResourceType.Kurin => await _context.Kurins
                .Where(k => k.KurinKey == resourceKey)
                .Select(k => new ResourceScopeModel(k.KurinKey, null, null))
                .FirstOrDefaultAsync(cancellationToken),

            // A box is addressed by what owns it: a гурток's by the гурток, the kurin's by the kurin.
            ResourceType.GroupDues => await _context.Groups
                .Where(g => g.GroupKey == resourceKey)
                .Select(g => new ResourceScopeModel(g.KurinKey, g.GroupKey, null))
                .FirstOrDefaultAsync(cancellationToken),

            ResourceType.GroupScore or ResourceType.GroupProbeEdition => await _context.Groups
                .Where(g => g.GroupKey == resourceKey)
                .Select(g => new ResourceScopeModel(g.KurinKey, g.GroupKey, null))
                .FirstOrDefaultAsync(cancellationToken),

            ResourceType.KurinScore or ResourceType.KurinScorePrivate or ResourceType.KurinSettings => await _context.Kurins
                .Where(k => k.KurinKey == resourceKey)
                .Select(k => new ResourceScopeModel(k.KurinKey, null, null))
                .FirstOrDefaultAsync(cancellationToken),

            ResourceType.KurinDues => await _context.Kurins
                .Where(k => k.KurinKey == resourceKey)
                .Select(k => new ResourceScopeModel(k.KurinKey, null, null))
                .FirstOrDefaultAsync(cancellationToken),

            ResourceType.PlanningSession => await _context.PlanningSessions
                .Where(p => p.PlanningSessionKey == resourceKey)
                .Select(p => new ResourceScopeModel(p.KurinKey, null, p.CreatedByUserKey))
                .FirstOrDefaultAsync(cancellationToken),

            ResourceType.Leadership => await GetLeadershipScopeAsync(resourceKey, cancellationToken),

            ResourceType.AgendaItem => await GetAgendaItemScopeAsync(resourceKey, cancellationToken),

            // Progress belongs to a person; the rules about it are the rules about them, so it
            // resolves through the same membership.
            ResourceType.ProbeProgress => await ProgressScopeAsync(
                _context.ProbeProgresses
                    .Where(p => p.ProbeProgressKey == resourceKey)
                    .Select(p => p.MemberKey),
                inKurinKey,
                cancellationToken),

            ResourceType.BadgeProgress => await ProgressScopeAsync(
                _context.BadgeProgresses
                    .Where(b => b.BadgeProgressKey == resourceKey)
                    .Select(b => b.MemberKey),
                inKurinKey,
                cancellationToken),

            _ => null
        };
    }

    public async Task<IReadOnlyList<MembershipBranchRowModel>> GetOpenMembershipBranchesAsync(
        ResourceType resourceType,
        Guid resourceKey,
        CancellationToken cancellationToken = default)
    {
        if (await MemberOfAsync(resourceType, resourceKey, cancellationToken) is not { } memberKey)
        {
            return [];
        }

        return await (
                from membership in _context.Memberships
                where membership.MemberKey == memberKey && membership.LeftAtUtc == null
                join branch in _context.Set<KurinBranchNumber>() on membership.KurinKey equals branch.KurinKey
                select new MembershipBranchRowModel(membership.Kind, branch.Branch))
            .ToListAsync(cancellationToken);
    }

    public async Task<Guid?> GetMemberAccountKeyAsync(
        ResourceType resourceType,
        Guid resourceKey,
        CancellationToken cancellationToken = default)
    {
        if (await MemberOfAsync(resourceType, resourceKey, cancellationToken) is not { } memberKey)
        {
            return null;
        }

        // From the memberships, closed ones included, like every other access answer: a person
        // released from their last kurin still has the rows that say whose account they were.
        return await _context.Memberships
            .Where(ms => ms.MemberKey == memberKey && ms.UserKey != null)
            .Select(ms => ms.UserKey)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>The person a resource is about: a person and their data, or the owner of a progress record.</summary>
    private async Task<Guid?> MemberOfAsync(ResourceType resourceType, Guid resourceKey, CancellationToken cancellationToken)
    {
        return resourceType switch
        {
            ResourceType.Member or ResourceType.MemberContacts or ResourceType.MemberBirthDate
                or ResourceType.MemberBirthday or ResourceType.MemberAddress or ResourceType.MemberParents
                or ResourceType.MemberExtras => resourceKey,
            ResourceType.ProbeProgress => await _context.ProbeProgresses
                .Where(p => p.ProbeProgressKey == resourceKey)
                .Select(p => (Guid?)p.MemberKey)
                .FirstOrDefaultAsync(cancellationToken),
            ResourceType.BadgeProgress => await _context.BadgeProgresses
                .Where(b => b.BadgeProgressKey == resourceKey)
                .Select(b => (Guid?)b.MemberKey)
                .FirstOrDefaultAsync(cancellationToken),
            _ => null
        };
    }

    private Task<ResourceScopeModel?> MembershipScopeAsync(
        Guid memberKey,
        Guid inKurinKey,
        CancellationToken cancellationToken)
        => _context.Memberships
            .Where(ms => ms.MemberKey == memberKey
                         && ms.KurinKey == inKurinKey
                         && ms.LeftAtUtc == null)
            .Select(ms => new ResourceScopeModel(ms.KurinKey, ms.GroupKey, ms.UserKey))
            .FirstOrDefaultAsync(cancellationToken);

    private async Task<ResourceScopeModel?> ProgressScopeAsync(
        IQueryable<Guid> memberKeys,
        Guid inKurinKey,
        CancellationToken cancellationToken)
    {
        var memberKey = await memberKeys.FirstOrDefaultAsync(cancellationToken);
        return memberKey == Guid.Empty
            ? null
            : await MembershipScopeAsync(memberKey, inKurinKey, cancellationToken);
    }

    public async Task<LedGroupSourcesRowModel> GetLedGroupSourcesAsync(
        Guid userKey,
        Guid kurinKey,
        CancellationToken cancellationToken = default)
    {
        var officeGroups = await _context.LeadershipHistories
            .Where(h => h.EndDate == null)
            .Join(
                _context.Leaderships.Where(l => l.Type == LeadershipType.Group && l.GroupKey != null),
                h => h.LeadershipKey,
                l => l.LeadershipKey,
                (h, l) => new { h.MemberKey, GroupKey = l.GroupKey!.Value })
            .Join(
                _context.Memberships.Where(ms => ms.UserKey == userKey
                                                 && ms.KurinKey == kurinKey
                                                 && ms.LeftAtUtc == null),
                x => x.MemberKey,
                ms => ms.MemberKey,
                (x, ms) => x.GroupKey)
            .ToListAsync(cancellationToken);

        var assigned = await _context.MentorAssignments
            .Where(a => a.MentorUserKey == userKey && a.RevokedAtUtc == null)
            .Select(a => a.GroupKey)
            .ToListAsync(cancellationToken);

        var ownGroupKey = await _context.Memberships
            .Where(ms => ms.KurinKey == kurinKey
                         && ms.UserKey == userKey
                         && ms.LeftAtUtc == null
                         && ms.GroupKey != null)
            .Select(ms => ms.GroupKey)
            .FirstOrDefaultAsync(cancellationToken);

        return new LedGroupSourcesRowModel(officeGroups, assigned, ownGroupKey);
    }

    /// <summary>
    /// An agenda item is owned by its author and reaches every гурток it is assigned to, so a
    /// Виховник moderates anything targeting a group he leads.
    /// </summary>
    private async Task<ResourceScopeModel?> GetAgendaItemScopeAsync(Guid agendaItemKey, CancellationToken cancellationToken)
    {
        var item = await _context.AgendaItems
            .Where(a => a.AgendaItemKey == agendaItemKey)
            .Select(a => new { a.KurinKey, a.CreatedByUserKey })
            .FirstOrDefaultAsync(cancellationToken);

        if (item is null)
        {
            return null;
        }

        var groupKeys = await _context.AgendaAssignments
            .Where(a => a.AgendaItemKey == agendaItemKey && a.TargetType == AgendaTargetType.Group)
            .Select(a => a.TargetKey)
            .Distinct()
            .ToListAsync(cancellationToken);

        return new ResourceScopeModel(item.KurinKey, null, item.CreatedByUserKey, groupKeys);
    }

    /// <summary>
    /// The journal is the kurin's, and it reaches every гурток in it: an own-group reader who leads
    /// any of them may open it, and the read itself narrows the entries to his гуртки. A scope of
    /// the kurin alone would refuse every own-group reader at the door.
    /// </summary>
    private async Task<ResourceScopeModel?> GetJournalScopeAsync(Guid kurinKey, CancellationToken cancellationToken)
    {
        if (!await _context.Kurins.AnyAsync(k => k.KurinKey == kurinKey, cancellationToken))
        {
            return null;
        }

        var groupKeys = await _context.Groups
            .Where(g => g.KurinKey == kurinKey)
            .Select(g => g.GroupKey)
            .ToListAsync(cancellationToken);

        return new ResourceScopeModel(kurinKey, null, null, groupKeys);
    }

    private async Task<ResourceScopeModel?> GetLeadershipScopeAsync(Guid leadershipKey, CancellationToken cancellationToken)
    {
        var leadership = await _context.Leaderships
            .Where(l => l.LeadershipKey == leadershipKey)
            .Select(l => new { l.KurinKey, l.GroupKey })
            .FirstOrDefaultAsync(cancellationToken);

        if (leadership is null)
        {
            return null;
        }

        if (leadership.KurinKey.HasValue)
        {
            return new ResourceScopeModel(leadership.KurinKey.Value, leadership.GroupKey, null);
        }

        if (!leadership.GroupKey.HasValue)
        {
            return null;
        }

        return await _context.Groups
            .Where(g => g.GroupKey == leadership.GroupKey.Value)
            .Select(g => new ResourceScopeModel(g.KurinKey, g.GroupKey, null))
            .FirstOrDefaultAsync(cancellationToken);
    }
}

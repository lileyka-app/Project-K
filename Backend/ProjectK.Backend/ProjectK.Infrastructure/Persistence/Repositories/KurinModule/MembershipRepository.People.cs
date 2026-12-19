using ProjectK.Common.Entities.MemberModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Models.MemberModule;

namespace ProjectK.Infrastructure.Persistence.Repositories.KurinModule;

/// <summary>The people a kurin's screens list: roster rows, a person found in their kurin, the kurin's members and the mentor candidates.</summary>
public partial class MembershipRepository
{
    public Task<IReadOnlyList<MemberListRowModel>> GetRosterRowsByKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => ProjectRosterRowsAsync(OpenMemberships.Where(ms => ms.KurinKey == kurinKey), cancellationToken);

    public Task<IReadOnlyList<MemberListRowModel>> GetRosterRowsByGroupAsync(Guid groupKey, CancellationToken cancellationToken = default)
        => ProjectRosterRowsAsync(OpenMemberships.Where(ms => ms.GroupKey == groupKey), cancellationToken);

    // Single projection shared by the kurin- and group-scoped roster reads. It reads a list of
    // memberships and joins the person behind each across the module line — a read, never a write: the same member seen from two kurins is two
    // entries, each placed by its own membership. One SQL, no Include graph. Every field is read as
    // stored: who is кадра and which office names them is RegistryMapping's to say, what the caller
    // may see is GetMembersQuery's to mask.
    private async Task<IReadOnlyList<MemberListRowModel>> ProjectRosterRowsAsync(
        IQueryable<Membership> memberships,
        CancellationToken cancellationToken)
    {
        var source = from ms in memberships
                     join person in Context.Members on ms.MemberKey equals person.MemberKey
                     select new { Placement = ms, Person = person };

        return await source
            .Select(x => new MemberListRowModel
            {
                MemberKey = x.Person.MemberKey,
                GroupKey = x.Placement.GroupKey,
                GroupName = Context.Groups.Where(g => g.GroupKey == x.Placement.GroupKey).Select(g => g.Name).FirstOrDefault(),
                KurinKey = x.Placement.KurinKey,
                UserKey = x.Person.UserKey,
                FirstName = x.Person.FirstName,
                MiddleName = x.Person.MiddleName,
                LastName = x.Person.LastName,
                Email = x.Person.Email,
                PhoneNumber = x.Person.PhoneNumber,
                DateOfBirth = x.Person.DateOfBirth,
                Address = x.Person.Address,
                School = x.Person.School,
                StoredPlastLevel = x.Person.LatestPlastLevel,
                ProfilePhotoBlobName = x.Person.ProfilePhotoBlobName,
                ProfileVerificationStatus = x.Person.ProfileVerificationStatus,
                ProfileVerifiedAtUtc = x.Person.ProfileVerifiedAtUtc,
                ProfileVerifiedByUserKey = x.Person.ProfileVerifiedByUserKey,
                ProfileVerificationNote = x.Person.ProfileVerificationNote,
                IsPlastunka = x.Person.IsPlastunka,
                PlastLevels = x.Person.PlastLevelHistory
                    .Where(h => !h.AwaitsConfirmation)
                    .Select(h => new MemberListLevelModel(h.PlastLevelHistoryKey, h.MemberKey, h.PlastLevel, h.DateAchieved, h.IsPlastunka))
                    .ToList(),
                // Offices of this kurin only: a role held in another kurin is not this kurin's to
                // show, and would be named by this kurin's own role names.
                Offices = Context.Offices
                    .Where(h => h.MemberKey == x.Person.MemberKey
                        && h.EndDate == null
                        && h.Leadership.EndDate == null
                        && (h.Leadership.KurinKey == x.Placement.KurinKey
                            || Context.Groups.Any(g => g.GroupKey == h.Leadership.GroupKey && g.KurinKey == x.Placement.KurinKey)))
                    .Select(h => new MemberListOfficeModel(
                        h.LeadershipHistoryKey,
                        h.MemberKey,
                        h.LeadershipKey,
                        h.Role,
                        h.Leadership.Type,
                        h.Leadership.KurinKey,
                        Context.Groups.Where(g => g.GroupKey == h.Leadership.GroupKey).Select(g => g.Name).FirstOrDefault(),
                        h.StartDate,
                        h.EndDate,
                        h.Leadership.EndDate))
                    .ToList(),
                // Закріплення виховника ведеться на акаунт, а не на людину, тож людина без
                // акаунта не має закріплень — і список порожній, а не помилковий.
                Assignments = (from assignment in Context.MentorAssignments
                               join assigned in Context.Groups on assignment.GroupKey equals assigned.GroupKey
                               where x.Person.UserKey != null
                                   && assignment.MentorUserKey == x.Person.UserKey
                                   && assigned.KurinKey == x.Placement.KurinKey
                               orderby assigned.Name
                               select new MemberListAssignmentModel(assigned.Name, assigned.KurinKey, assignment.RevokedAtUtc))
                    .ToList(),
                Warnings = x.Person.MemberWarnings
                    .Where(w => w.RevokedAtUtc == null)
                    .Select(w => new MemberListWarningModel(
                        w.MemberWarningKey, w.MemberKey, w.Level, w.IssuedAtUtc, w.ExpiresAtUtc, w.IssuedByUserKey, w.RevokedByUserKey, w.RevokedAtUtc))
                    .ToList()
            })
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public Task<KurinMemberModel?> FindInLatestKurinAsync(Guid memberKey, CancellationToken cancellationToken = default)
        => InLatestKurin(Context.Members.Where(m => m.MemberKey == memberKey)).FirstOrDefaultAsync(cancellationToken);

    public Task<KurinMemberModel?> FindInLatestKurinByAccountAsync(Guid userKey, CancellationToken cancellationToken = default)
        => InLatestKurin(Context.Members.Where(m => m.UserKey == userKey)).FirstOrDefaultAsync(cancellationToken);

    public Task<KurinMemberModel?> FindInYouthKurinAsync(Guid memberKey, CancellationToken cancellationToken = default)
        => (from m in Context.Members.Where(m => m.MemberKey == memberKey)
            from ms in OpenMemberships
                .Where(candidate => candidate.MemberKey == m.MemberKey)
                .OrderByDescending(candidate => Context.Kurins.Any(k => k.KurinKey == candidate.KurinKey && k.Branch == Ulad.UPYu))
                .ThenByDescending(candidate => candidate.JoinedAtUtc)
                .Take(1)
            select new KurinMemberModel(
                new MemberSummaryModel(m.MemberKey, m.UserKey, m.FirstName, m.LastName, m.Email, m.ProfilePhotoBlobName, m.IsPlastunka),
                ms.KurinKey,
                ms.GroupKey))
            .FirstOrDefaultAsync(cancellationToken);

    public Task<KurinMemberModel?> FindInKurinByAccountAsync(Guid userKey, Guid kurinKey, CancellationToken cancellationToken = default)
        => (from m in Context.Members.Where(m => m.UserKey == userKey)
            from ms in OpenMemberships
                .Where(candidate => candidate.MemberKey == m.MemberKey && candidate.KurinKey == kurinKey)
                .OrderByDescending(candidate => candidate.JoinedAtUtc)
                .Take(1)
            select new KurinMemberModel(
                new MemberSummaryModel(m.MemberKey, m.UserKey, m.FirstName, m.LastName, m.Email, m.ProfilePhotoBlobName, m.IsPlastunka),
                ms.KurinKey,
                ms.GroupKey))
            .FirstOrDefaultAsync(cancellationToken);

    private IQueryable<KurinMemberModel> InLatestKurin(IQueryable<Member> people)
        => from m in people
           from ms in OpenMemberships
               .Where(candidate => candidate.MemberKey == m.MemberKey)
               .OrderByDescending(candidate => candidate.JoinedAtUtc)
               .Take(1)
           select new KurinMemberModel(
               new MemberSummaryModel(m.MemberKey, m.UserKey, m.FirstName, m.LastName, m.Email, m.ProfilePhotoBlobName, m.IsPlastunka),
               ms.KurinKey,
               ms.GroupKey);

    // Read across the module line, like the roster: the placement and the person in one SQL, so a
    // kurin's people cost one round trip and not one per membership.
    public async Task<IReadOnlyCollection<KurinMemberModel>> GetMembersInKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await (from ms in OpenMemberships.Where(ms => ms.KurinKey == kurinKey)
                  join m in Context.Members on ms.MemberKey equals m.MemberKey
                  select new KurinMemberModel(
                      new MemberSummaryModel(m.MemberKey, m.UserKey, m.FirstName, m.LastName, m.Email, m.ProfilePhotoBlobName, m.IsPlastunka),
                      ms.KurinKey,
                      ms.GroupKey))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyCollection<KurinMemberModel>> GetMembersInKurinAsync(Guid kurinKey, MemberSelectionModel selection, CancellationToken cancellationToken = default)
    {
        var memberKeys = selection.MemberKeys.ToList();
        var groupKeys = selection.GroupKeys.ToList();
        var accountKeys = selection.AccountKeys.ToList();

        return await (from ms in OpenMemberships.Where(ms => ms.KurinKey == kurinKey)
                      join m in Context.Members on ms.MemberKey equals m.MemberKey
                      where memberKeys.Contains(m.MemberKey)
                          || (ms.GroupKey != null && groupKeys.Contains(ms.GroupKey.Value))
                          || (m.UserKey != null && accountKeys.Contains(m.UserKey.Value))
                      select new KurinMemberModel(
                          new MemberSummaryModel(m.MemberKey, m.UserKey, m.FirstName, m.LastName, m.Email, m.ProfilePhotoBlobName, m.IsPlastunka),
                          ms.KurinKey,
                          ms.GroupKey))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MemberLookupRowModel>> GetMentorCandidatesAsync(Guid kurinKey, CancellationToken cancellationToken = default)
    {
        // One row per candidate, with the first office they hold in this kurin. It used to fan out
        // over the identity store's roles and collapse them again, which also meant showing an
        // office earned in a different kurin.
        var rows = await Context.Members
            .Where(m => OpenMemberships.Any(ms => ms.KurinKey == kurinKey && ms.MemberKey == m.MemberKey))
            .Where(m => m.UserKey != null)
            .Select(m => new
            {
                m.MemberKey,
                m.UserKey,
                m.FirstName,
                m.MiddleName,
                m.LastName,
                m.ProfilePhotoBlobName,
                m.IsPlastunka,
                // Read as its two halves: the enums are stored as numbers, so the office is put
                // together after the query.
                Office = (from history in Context.Offices
                          where history.MemberKey == m.MemberKey && history.EndDate == null
                          join office in Context.Leaderships
                              on history.LeadershipKey equals office.LeadershipKey
                          where office.EndDate == null
                              && (office.KurinKey == kurinKey
                                  || Context.Groups.Any(g => g.GroupKey == office.GroupKey && g.KurinKey == kurinKey))
                          orderby office.Type, history.Role
                          select new { office.Type, history.Role }).FirstOrDefault()
            })
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new MemberLookupRowModel(
                row.MemberKey,
                row.UserKey,
                row.FirstName,
                row.MiddleName,
                row.LastName,
                row.ProfilePhotoBlobName,
                row.Office is null ? null : new OfficeModel(row.Office.Type, row.Office.Role),
                row.IsPlastunka))
            .ToList();
    }
}

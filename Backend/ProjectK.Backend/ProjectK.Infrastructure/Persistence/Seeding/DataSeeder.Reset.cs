using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Rules.IdentityModule;
using ProjectK.Infrastructure.Persistence;

namespace ProjectK.Infrastructure.Persistence.Seeding;

/// <summary>Wiping the seeder's kurin 1 back to nothing before it is filled again: its planning, progress, journal and agenda.</summary>
public sealed partial class DataSeeder
{
    private static async Task ResetKurin1DataAsync(AppDbContext dbContext, UserManager<AppUser> userManager)
    {
        var kurin1 = await FindSeederKurinAsync(dbContext);
        if (kurin1 == null)
        {
            return;
        }

        var kurinKey = kurin1.KurinKey;
        var groupKeys = await dbContext.Groups
            .IgnoreQueryFilters()
            .Where(g => g.KurinKey == kurinKey)
            .Select(g => g.GroupKey)
            .ToListAsync();

        var memberKeys = await dbContext.Memberships
            .Where(ms => ms.KurinKey == kurinKey)
            .Select(ms => ms.MemberKey)
            .Distinct()
            .ToListAsync();

        // An administrator is not demo data. The seeded one was spared here by address alone, which
        // spared exactly the account that is cheapest to recreate and none of the ones that are not:
        // an administrator configured by hand, who happens to stand in kurin 1, was deleted outright.
        var administratorIds = (await userManager.GetUsersInRoleAsync(SystemRoleRules.Admin))
            .Select(administrator => administrator.Id)
            .ToHashSet();

        // Whose accounts these are is said by membership: the account itself no longer names a kurin.
        var accountKeysHere = await dbContext.Memberships
            .Where(ms => ms.KurinKey == kurinKey && ms.UserKey != null)
            .Select(ms => ms.UserKey!.Value)
            .Distinct()
            .ToListAsync();

        var usersToDelete = await userManager.Users
            .Where(u => accountKeysHere.Contains(u.Id))
            .ToListAsync();

        var deletedUsers = usersToDelete.Where(u => !administratorIds.Contains(u.Id)).ToList();
        foreach (var user in deletedUsers)
        {
            await userManager.DeleteAsync(user);
        }

        // Their queue entries go too (invitations cascade with them). Left behind, an entry keeps
        // its address "waiting", and adding someone with it again was refused as a conflict.
        var deletedEmails = deletedUsers
            .Where(user => user.Email is not null)
            .Select(user => user.Email!)
            .ToList();
        dbContext.WaitlistEntries.RemoveRange(
            await dbContext.WaitlistEntries.Where(entry => deletedEmails.Contains(entry.Email)).ToListAsync());

        await RemovePlanningAsync(dbContext, kurinKey);

        await RemoveProgressAsync(dbContext, kurinKey, memberKeys);

        var plastLevelHistories = await dbContext.PlastLevelHistories
            .Where(p => memberKeys.Contains(p.MemberKey))
            .ToListAsync();
        dbContext.PlastLevelHistories.RemoveRange(plastLevelHistories);

        var memberAwards = await dbContext.MemberAwards
            .Where(a => a.KurinKey == kurinKey || memberKeys.Contains(a.MemberKey))
            .ToListAsync();
        dbContext.MemberAwards.RemoveRange(memberAwards);

        var memberWarnings = await dbContext.MemberWarnings
            .Where(w => memberKeys.Contains(w.MemberKey))
            .ToListAsync();
        dbContext.MemberWarnings.RemoveRange(memberWarnings);

        var leadershipKeys = await dbContext.Leaderships
            .Where(l => l.KurinKey == kurinKey || (l.GroupKey != null && groupKeys.Contains(l.GroupKey.Value)))
            .Select(l => l.LeadershipKey)
            .ToListAsync();

        if (leadershipKeys.Count > 0)
        {
            var leadershipHistories = await dbContext.Offices
                .Where(h => memberKeys.Contains(h.MemberKey) || leadershipKeys.Contains(h.LeadershipKey))
                .ToListAsync();
            dbContext.Offices.RemoveRange(leadershipHistories);
        }

        var leaderships = await dbContext.Leaderships
            .Where(l => l.KurinKey == kurinKey || (l.GroupKey != null && groupKeys.Contains(l.GroupKey.Value)))
            .ToListAsync();
        dbContext.Leaderships.RemoveRange(leaderships);

        var mentorAssignments = await dbContext.MentorAssignments
            .Where(a => groupKeys.Contains(a.GroupKey))
            .ToListAsync();
        dbContext.MentorAssignments.RemoveRange(mentorAssignments);

        // The agenda is seeded too, and unlike people it is not keyed on anything that would
        // stop a second run from adding the same сходини again — so it is wiped with the rest.
        await RemoveAgendaAsync(dbContext, kurinKey);

        // Dues and score hold the kurin by key with no foreign key, so removing the kurin leaves
        // them behind; the next run would add a second year of вкладка and points on top.
        dbContext.DuesEntries.RemoveRange(await dbContext.DuesEntries.Where(e => e.KurinKey == kurinKey).ToListAsync());
        dbContext.DuesCharges.RemoveRange(await dbContext.DuesCharges.Where(c => c.KurinKey == kurinKey).ToListAsync());
        dbContext.DuesConcessions.RemoveRange(await dbContext.DuesConcessions.Where(c => c.KurinKey == kurinKey).ToListAsync());
        dbContext.DuesConcessionGrants.RemoveRange(await dbContext.DuesConcessionGrants.Where(g => g.KurinKey == kurinKey).ToListAsync());
        dbContext.GroupDuesRates.RemoveRange(await dbContext.GroupDuesRates.Where(r => r.KurinKey == kurinKey).ToListAsync());
        dbContext.KurinDuesRates.RemoveRange(await dbContext.KurinDuesRates.Where(r => r.KurinKey == kurinKey).ToListAsync());

        dbContext.KurinScoreSettings.RemoveRange(await dbContext.KurinScoreSettings.Where(s => s.KurinKey == kurinKey).ToListAsync());
        dbContext.ScoreRules.RemoveRange(await dbContext.ScoreRules.Where(r => r.KurinKey == kurinKey).ToListAsync());
        dbContext.ScoreAttendanceRates.RemoveRange(await dbContext.ScoreAttendanceRates.Where(r => r.KurinKey == kurinKey).ToListAsync());
        dbContext.ScoreItems.RemoveRange(await dbContext.ScoreItems.Where(i => i.KurinKey == kurinKey).ToListAsync());
        dbContext.ScoreStages.RemoveRange(await dbContext.ScoreStages.Where(s => s.KurinKey == kurinKey).ToListAsync());
        dbContext.ScoreAttendances.RemoveRange(await dbContext.ScoreAttendances.Where(a => a.KurinKey == kurinKey).ToListAsync());
        dbContext.ScoreNotHeldOccurrences.RemoveRange(await dbContext.ScoreNotHeldOccurrences.Where(n => n.KurinKey == kurinKey).ToListAsync());
        dbContext.ScoreEntries.RemoveRange(await dbContext.ScoreEntries.Where(e => e.KurinKey == kurinKey).ToListAsync());
        dbContext.ScoreGroupMoves.RemoveRange(await dbContext.ScoreGroupMoves.Where(m => m.KurinKey == kurinKey).ToListAsync());
        dbContext.ScoreHistory.RemoveRange(await dbContext.ScoreHistory.Where(e => e.KurinKey == kurinKey).ToListAsync());
        dbContext.KurinJournalEntries.RemoveRange(await dbContext.KurinJournalEntries.Where(e => e.KurinKey == kurinKey).ToListAsync());
        dbContext.KvBookEntries.RemoveRange(await dbContext.KvBookEntries.Where(e => e.KurinKey == kurinKey).ToListAsync());
        dbContext.KvBookCriteria.RemoveRange(await dbContext.KvBookCriteria.Where(c => c.KurinKey == kurinKey).ToListAsync());

        // The seeder wipes its own demo kurin outright, people included — the reset exists to
        // give every run the same starting point, and these are not real people.
        // Their memberships in other kurins too: the person goes, and one left behind shows up nameless there.
        var memberships = await dbContext.Memberships
            .Where(ms => ms.KurinKey == kurinKey || memberKeys.Contains(ms.MemberKey))
            .ToListAsync();
        dbContext.Memberships.RemoveRange(memberships);

        var members = await dbContext.Members
            .Where(m => memberKeys.Contains(m.MemberKey))
            .ToListAsync();
        dbContext.Members.RemoveRange(members);

        var groups = await dbContext.Groups
            .IgnoreQueryFilters()
            .Where(g => g.KurinKey == kurinKey)
            .ToListAsync();
        dbContext.Groups.RemoveRange(groups);

        dbContext.Kurins.Remove(kurin1);

        await dbContext.SaveChangesAsync();
    }

    private static async Task RemovePlanningAsync(AppDbContext dbContext, Guid kurinKey)
    {
        var planningSessionKeys = await dbContext.PlanningSessions
            .Where(s => s.KurinKey == kurinKey)
            .Select(s => s.PlanningSessionKey)
            .ToListAsync();

        var planningParticipantKeys = await dbContext.PlanningParticipants
            .Where(p => planningSessionKeys.Contains(p.PlanningSessionKey))
            .Select(p => p.PlanningParticipantKey)
            .ToListAsync();

        if (planningParticipantKeys.Count > 0)
        {
            var busyRanges = await dbContext.ParticipantBusyRanges
                .Where(r => planningParticipantKeys.Contains(r.PlanningParticipantKey))
                .ToListAsync();
            dbContext.ParticipantBusyRanges.RemoveRange(busyRanges);
        }

        if (planningSessionKeys.Count > 0)
        {
            var planningParticipants = await dbContext.PlanningParticipants
                .Where(p => planningSessionKeys.Contains(p.PlanningSessionKey))
                .ToListAsync();
            dbContext.PlanningParticipants.RemoveRange(planningParticipants);

            var planningSessions = await dbContext.PlanningSessions
                .Where(s => s.KurinKey == kurinKey)
                .ToListAsync();
            dbContext.PlanningSessions.RemoveRange(planningSessions);
        }
    }

    private static async Task RemoveProgressAsync(AppDbContext dbContext, Guid kurinKey, List<Guid> memberKeys)
    {
        var badgeProgressKeys = await dbContext.BadgeProgresses
            .Where(p => p.KurinKey == kurinKey || memberKeys.Contains(p.MemberKey))
            .Select(p => p.BadgeProgressKey)
            .ToListAsync();

        await RemoveJournalOfAsync(dbContext, badgeProgressKeys);

        var badgeProgresses = await dbContext.BadgeProgresses
            .Where(p => p.KurinKey == kurinKey || memberKeys.Contains(p.MemberKey))
            .ToListAsync();
        dbContext.BadgeProgresses.RemoveRange(badgeProgresses);

        var probeProgressKeys = await dbContext.ProbeProgresses
            .Where(p => p.KurinKey == kurinKey || memberKeys.Contains(p.MemberKey))
            .Select(p => p.ProbeProgressKey)
            .ToListAsync();

        await RemoveJournalOfAsync(dbContext, probeProgressKeys);

        var probePointProgresses = await dbContext.ProbePointProgresses
            .Where(p => p.KurinKey == kurinKey || memberKeys.Contains(p.MemberKey))
            .ToListAsync();
        dbContext.ProbePointProgresses.RemoveRange(probePointProgresses);

        var probeProgresses = await dbContext.ProbeProgresses
            .Where(p => p.KurinKey == kurinKey || memberKeys.Contains(p.MemberKey))
            .ToListAsync();
        dbContext.ProbeProgresses.RemoveRange(probeProgresses);
    }

    private static async Task RemoveJournalOfAsync(AppDbContext dbContext, List<Guid> subjectKeys)
    {
        if (subjectKeys.Count == 0)
        {
            return;
        }

        var entries = await dbContext.KurinJournalEntries
            .Where(e => subjectKeys.Contains(e.SubjectKey))
            .ToListAsync();
        dbContext.KurinJournalEntries.RemoveRange(entries);
    }

    private static async Task RemoveAgendaAsync(AppDbContext dbContext, Guid kurinKey)
    {
        var agendaItemKeys = await dbContext.AgendaItems
            .Where(a => a.KurinKey == kurinKey)
            .Select(a => a.AgendaItemKey)
            .ToListAsync();

        if (agendaItemKeys.Count > 0)
        {
            var agendaResponses = await dbContext.AgendaResponses
                .Where(r => agendaItemKeys.Contains(r.AgendaItemKey))
                .ToListAsync();
            dbContext.AgendaResponses.RemoveRange(agendaResponses);

            var agendaAssignments = await dbContext.AgendaAssignments
                .Where(a => agendaItemKeys.Contains(a.AgendaItemKey))
                .ToListAsync();
            dbContext.AgendaAssignments.RemoveRange(agendaAssignments);

            var agendaItems = await dbContext.AgendaItems
                .Where(a => a.KurinKey == kurinKey)
                .ToListAsync();
            dbContext.AgendaItems.RemoveRange(agendaItems);
        }

        var agendaCategories = await dbContext.AgendaCategories
            .Where(c => c.KurinKey == kurinKey)
            .ToListAsync();
        dbContext.AgendaCategories.RemoveRange(agendaCategories);
    }
}

using ProjectK.Common.Dtos.JournalModule;
using ProjectK.Common.Entities.JournalModule;
using ProjectK.Common.Entities.MemberModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.ProbesAndBadgesModule;
using ProjectK.Common.Rules.IdentityModule;
using ProjectK.Common.Rules.JournalModule;
using ProjectK.Common.Rules.KurinModule;

namespace ProjectK.Infrastructure.Persistence.Seeding.Demo;

/// <summary>The journal entries the handlers would have written for what the other passes seed.</summary>
public partial class DemoDataSeeder
{
    private static readonly string ZvyazkovyiRole = SystemRoleRules.ForOffice(LeadershipType.KV, LeadershipRole.Zvyazkovyi);
    private static readonly string VykhovnykRole = SystemRoleRules.ForOffice(LeadershipType.KV, LeadershipRole.Vykhovnyk);

    /// <summary>
    /// The journal entry the status handlers write for one step of a проба or a вмілість, so the
    /// demo's history reads as if the people in it had done it through the app.
    /// </summary>
    private void AddJournalEntry(
        DemoMember subject,
        Guid kurinKey,
        JournalArea area,
        string action,
        Guid subjectKey,
        string label,
        Enum? fromStatus,
        Enum toStatus,
        DemoMember actor,
        string actorRole,
        DateTime occurredAtUtc,
        string? note) =>
        AddJournalEntry(
            subject, kurinKey, area, action, subjectKey, label,
            JournalChangeRules.Of(("status", fromStatus, toStatus)), actor, actorRole, occurredAtUtc, note);

    /// <summary>The journal entry a handler writes for one change of a member's record.</summary>
    private void AddJournalEntry(
        DemoMember subject,
        Guid kurinKey,
        JournalArea area,
        string action,
        Guid subjectKey,
        string label,
        IReadOnlyList<JournalChangeDto> changes,
        DemoMember actor,
        string actorRole,
        DateTime occurredAtUtc,
        string? note = null)
    {
        _dbContext.KurinJournalEntries.Add(new KurinJournalEntry
        {
            KurinKey = kurinKey,
            OccurredAtUtc = occurredAtUtc,
            ActorUserKey = actor.UserKey,
            ActorName = actor.FullName,
            ActorRole = actorRole,
            Area = area,
            Action = action,
            SubjectMemberKey = subject.Key,
            SubjectMemberName = subject.FullName,
            SubjectGroupKey = subject.GroupKey,
            SubjectKey = subjectKey,
            SubjectLabel = label,
            Changes = changes.ToList(),
            Note = note
        });
    }

    private void AddAwardEntries(MemberAward award, DemoMember subject, DemoMember submitter, string submitterRole, DemoMember? reviewer)
    {
        var label = KurinReportRules.AwardLevel(award.Level!.Value);
        AddJournalEntry(
            subject, award.KurinKey, JournalArea.Award, JournalActionRules.Award.Added, award.MemberAwardKey, label,
            JournalChangeRules.Added(
                ("level", award.Level),
                ("dateAcquired", award.DateAcquired),
                ("note", award.Note),
                ("status", BadgeProgressStatus.Submitted)),
            submitter, submitterRole, award.SubmittedAtUtc!.Value);

        if (reviewer is not null && award.ReviewedAtUtc is { } reviewedAt)
        {
            AddJournalEntry(
                subject, award.KurinKey, JournalArea.Award, JournalActionRules.Award.Confirmed, award.MemberAwardKey, label,
                JournalChangeRules.Of(("status", BadgeProgressStatus.Submitted, award.Status)),
                reviewer, ZvyazkovyiRole, reviewedAt);
        }
    }

    private void AddWarningEntries(MemberWarning warning, DemoMember subject, DemoMember issuer, string issuerRole, DemoMember? revoker)
    {
        var label = KurinReportRules.WarningLevel(warning.Level);
        AddJournalEntry(
            subject, warning.KurinKey, JournalArea.Warning, JournalActionRules.Warning.Given, warning.MemberWarningKey, label,
            JournalChangeRules.Added(("level", warning.Level), ("expiresAtUtc", warning.ExpiresAtUtc)),
            issuer, issuerRole, warning.IssuedAtUtc);

        if (revoker is not null && warning.RevokedAtUtc is { } revokedAt)
        {
            AddJournalEntry(
                subject, warning.KurinKey, JournalArea.Warning, JournalActionRules.Warning.Cancelled, warning.MemberWarningKey, label,
                JournalChangeRules.Removed(
                    ("level", warning.Level),
                    ("issuedAtUtc", warning.IssuedAtUtc),
                    ("expiresAtUtc", warning.ExpiresAtUtc)),
                revoker, ZvyazkovyiRole, revokedAt);
        }
    }
}

using Moq;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.Badge;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.Probe;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Rules;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;
using ProjectK.BusinessLogic.Tests.TestHelpers;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.JournalModule;
using ProjectK.Common.Entities.JournalModule;
using ProjectK.Common.Entities.ProbesAndBadgesModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Enums.ProbesAndBadgesModule;
using ProjectK.Common.Rules.JournalModule;

namespace ProjectK.BusinessLogic.Tests.ProbesAndBadgesModule;

/// <summary>
/// The status history on a проба or a вмілість comes from the kurin's journal now, but the clients
/// still read it as it was: the same action names, the same statuses, oldest first — and a list
/// asks the journal once, however long it is.
/// </summary>
public class ProgressHistoryRulesTests
{
    private readonly Guid _kurinKey = Guid.NewGuid();
    private readonly Guid _memberKey = Guid.NewGuid();
    private readonly DateTime _start = new(2026, 5, 1, 10, 0, 0, DateTimeKind.Utc);

    private KurinJournalEntry Entry(Guid subjectKey, string action, string? from, string? to, int minutes, string? note = null) => new()
    {
        KurinKey = _kurinKey,
        OccurredAtUtc = _start.AddMinutes(minutes),
        ActorUserKey = Guid.NewGuid(),
        ActorName = "Марта",
        ActorRole = "KV:Vykhovnyk",
        Area = action.StartsWith("Probe.", StringComparison.Ordinal) ? JournalArea.Probe : JournalArea.Badge,
        Action = action,
        SubjectMemberKey = _memberKey,
        SubjectKey = subjectKey,
        SubjectLabel = "label",
        Changes = from is null && to is null ? [] : [new JournalChangeDto("status", from, to)],
        Note = note
    };

    [Theory]
    [InlineData(JournalActionRules.Probe.Started, "NotStarted", "InProgress", "InProgress", ProbeProgressStatus.NotStarted, ProbeProgressStatus.InProgress)]
    [InlineData(JournalActionRules.Probe.Completed, "InProgress", "Completed", "Completed", ProbeProgressStatus.InProgress, ProbeProgressStatus.Completed)]
    [InlineData(JournalActionRules.Probe.Verified, "Completed", "Verified", "Verified", ProbeProgressStatus.Completed, ProbeProgressStatus.Verified)]
    [InlineData(JournalActionRules.Probe.Unverified, "Verified", "Completed", "Unverify", ProbeProgressStatus.Verified, ProbeProgressStatus.Completed)]
    [InlineData(JournalActionRules.Probe.Reopened, "Completed", "InProgress", "Unsign", ProbeProgressStatus.Completed, ProbeProgressStatus.InProgress)]
    public void ForProbe_ShouldReadAJournalStatusChangeAsTheOldTrailItem(
        string action, string from, string to, string oldAction, ProbeProgressStatus fromStatus, ProbeProgressStatus toStatus)
    {
        var progressKey = Guid.NewGuid();
        var entry = Entry(progressKey, action, from, to, 0, "так");

        var item = Assert.Single(ProgressHistoryRules.ForProbe(progressKey, [entry]));

        Assert.Equal(entry.KurinJournalEntryKey, item.ProbeProgressAuditEventKey);
        Assert.Equal(fromStatus, item.FromStatus);
        Assert.Equal(toStatus, item.ToStatus);
        Assert.Equal(oldAction, item.Action);
        Assert.Equal(entry.ActorUserKey, item.ActorUserKey);
        Assert.Equal("Марта", item.ActorName);
        Assert.Equal("KV:Vykhovnyk", item.ActorRole);
        Assert.Equal(entry.OccurredAtUtc, item.OccurredAtUtc);
        Assert.Equal("так", item.Note);
    }

    [Theory]
    [InlineData(JournalActionRules.Badge.Submitted, null, "Submitted", "Submitted", null, BadgeProgressStatus.Submitted)]
    [InlineData(JournalActionRules.Badge.Resubmitted, "Rejected", "Submitted", "Resubmitted", BadgeProgressStatus.Rejected, BadgeProgressStatus.Submitted)]
    [InlineData(JournalActionRules.Badge.Confirmed, "Submitted", "Confirmed", "Confirmed", BadgeProgressStatus.Submitted, BadgeProgressStatus.Confirmed)]
    [InlineData(JournalActionRules.Badge.Rejected, "Submitted", "Rejected", "Rejected", BadgeProgressStatus.Submitted, BadgeProgressStatus.Rejected)]
    [InlineData(JournalActionRules.Badge.ConfirmationRemoved, "Confirmed", "Rejected", "RemovedConfirmed", BadgeProgressStatus.Confirmed, BadgeProgressStatus.Rejected)]
    public void ForBadge_ShouldReadAJournalStatusChangeAsTheOldTrailItem(
        string action, string? from, string to, string oldAction, BadgeProgressStatus? fromStatus, BadgeProgressStatus toStatus)
    {
        var progressKey = Guid.NewGuid();
        var entry = Entry(progressKey, action, from, to, 0);

        var item = Assert.Single(ProgressHistoryRules.ForBadge(progressKey, [entry]));

        Assert.Equal(entry.KurinJournalEntryKey, item.BadgeProgressAuditEventKey);
        Assert.Equal(fromStatus, item.FromStatus);
        Assert.Equal(toStatus, item.ToStatus);
        Assert.Equal(oldAction, item.Action);
    }

    [Fact]
    public void ForProbe_ShouldKeepOnlyItsOwnStatusChanges_OldestFirst()
    {
        var progressKey = Guid.NewGuid();
        var journal = new[]
        {
            Entry(progressKey, JournalActionRules.Probe.Verified, "Completed", "Verified", 20),
            Entry(progressKey, JournalActionRules.Probe.PointSigned, null, null, 5),
            Entry(Guid.NewGuid(), JournalActionRules.Probe.Completed, "InProgress", "Completed", 1),
            Entry(progressKey, JournalActionRules.Probe.Completed, "InProgress", "Completed", 10)
        };

        var trail = ProgressHistoryRules.ForProbe(progressKey, journal);

        Assert.Equal(["Completed", "Verified"], trail.Select(item => item.Action));
    }

    [Fact]
    public void ForBadge_WithoutAStatusChange_ShouldFallBackToTheStatusTheActionLeads()
    {
        var progressKey = Guid.NewGuid();

        var item = Assert.Single(ProgressHistoryRules.ForBadge(progressKey, [Entry(progressKey, JournalActionRules.Badge.Confirmed, null, null, 0)]));

        Assert.Null(item.FromStatus);
        Assert.Equal(BadgeProgressStatus.Confirmed, item.ToStatus);
    }

    [Fact]
    public async Task BadgeList_ShouldReadTheJournalOnce_AndGiveEachItsOwnTrail()
    {
        var user = new Mock<ICurrentUserContext>();
        var journal = new JournalRecorder(user.Object);
        var first = new BadgeProgress { MemberKey = _memberKey, KurinKey = _kurinKey, BadgeId = "a", Status = BadgeProgressStatus.Confirmed };
        var second = new BadgeProgress { MemberKey = _memberKey, KurinKey = _kurinKey, BadgeId = "b", Status = BadgeProgressStatus.Submitted };
        var third = new BadgeProgress { MemberKey = _memberKey, KurinKey = _kurinKey, BadgeId = "c", Status = BadgeProgressStatus.Draft };
        journal.Entries.AddRange(
        [
            Entry(first.BadgeProgressKey, JournalActionRules.Badge.Submitted, null, "Submitted", 0),
            Entry(first.BadgeProgressKey, JournalActionRules.Badge.Confirmed, "Submitted", "Confirmed", 1),
            Entry(second.BadgeProgressKey, JournalActionRules.Badge.Submitted, null, "Submitted", 2)
        ]);

        var progresses = new Mock<IBadgeProgressRepository>();
        progresses.Setup(x => x.GetByMemberKeyAsync(_memberKey, It.IsAny<CancellationToken>())).ReturnsAsync([first, second, third]);
        var unitOfWork = new Mock<IUnitOfWork>();
        journal.Serves(unitOfWork);
        unitOfWork.SetupGet(x => x.BadgeProgresses).Returns(progresses.Object);
        var members = new Mock<IMemberModule>();
        members.Setup(x => x.ExistsAsync(_memberKey, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await new GetBadgeProgressesQueryHandler(unitOfWork.Object, members.Object)
            .Handle(new GetBadgeProgressesQuery(_memberKey), CancellationToken.None);

        var read = Assert.Single(journal.SubjectReads);
        Assert.Equal(new[] { first.BadgeProgressKey, second.BadgeProgressKey, third.BadgeProgressKey }.Order(), read.Order());

        var byKey = result.Data!.ToDictionary(item => item.BadgeProgressKey);
        Assert.Equal(["Submitted", "Confirmed"], byKey[first.BadgeProgressKey].AuditTrail.Select(item => item.Action));
        Assert.Equal(["Submitted"], byKey[second.BadgeProgressKey].AuditTrail.Select(item => item.Action));
        Assert.Empty(byKey[third.BadgeProgressKey].AuditTrail);
    }

    [Fact]
    public async Task ReviewQueue_ShouldReadTheJournalOnce_ForTheSubmittedOnly()
    {
        var user = new Mock<ICurrentUserContext>();
        user.SetupGet(x => x.UserId).Returns(Guid.NewGuid());
        var journal = new JournalRecorder(user.Object);
        var otherMember = Guid.NewGuid();
        var waiting = new BadgeProgress { MemberKey = _memberKey, KurinKey = _kurinKey, BadgeId = "a", Status = BadgeProgressStatus.Submitted };
        var alsoWaiting = new BadgeProgress { MemberKey = otherMember, KurinKey = _kurinKey, BadgeId = "b", Status = BadgeProgressStatus.Submitted };
        var done = new BadgeProgress { MemberKey = _memberKey, KurinKey = _kurinKey, BadgeId = "c", Status = BadgeProgressStatus.Confirmed };
        journal.Entries.Add(Entry(waiting.BadgeProgressKey, JournalActionRules.Badge.Submitted, null, "Submitted", 0, "прошу"));

        var members = new Mock<IMembershipDirectory>();
        members.Setup(x => x.GetMembersInKurinAsync(_kurinKey, It.IsAny<CancellationToken>())).ReturnsAsync(
        [
            KurinPeople.Of(_memberKey, null, _kurinKey, null, "Олесь", "Юнак", "", null),
            KurinPeople.Of(otherMember, null, _kurinKey, null, "Петро", "Юнак", "", null)
        ]);
        var progresses = new Mock<IBadgeProgressRepository>();
        progresses.Setup(x => x.GetByMemberKeysAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([waiting, alsoWaiting, done]);
        var unitOfWork = new Mock<IUnitOfWork>();
        journal.Serves(unitOfWork);
        unitOfWork.SetupGet(x => x.BadgeProgresses).Returns(progresses.Object);
        var permissions = new Mock<ICurrentPermissions>();
        permissions.Setup(x => x.GetCapabilityScopeAsync(It.IsAny<KurinCapability>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CapabilityScope.Kurin);

        var result = await new GetBadgeReviewQueueQueryHandler(
                UnitOfWorks.WithScopes(Mock.Of<IResourceScopeRepository>(), unitOfWork), members.Object, user.Object, FakeBlobReadLinks.Instance,
                permissions.Object, Mock.Of<IResourceScopeReader>())
            .Handle(new GetBadgeReviewQueueQuery(_kurinKey), CancellationToken.None);

        var read = Assert.Single(journal.SubjectReads);
        Assert.Equal(new[] { waiting.BadgeProgressKey, alsoWaiting.BadgeProgressKey }.Order(), read.Order());
        var item = Assert.Single(result.Data!, response => response.BadgeProgressKey == waiting.BadgeProgressKey);
        Assert.Equal("прошу", Assert.Single(item.AuditTrail).Note);
    }

    [Fact]
    public async Task Probe_ShouldCarryItsTrailFromTheJournal()
    {
        var user = new Mock<ICurrentUserContext>();
        var journal = new JournalRecorder(user.Object);
        var progress = new ProbeProgress { MemberKey = _memberKey, KurinKey = _kurinKey, ProbeId = "probe-1", Status = ProbeProgressStatus.Verified };
        journal.Entries.AddRange(
        [
            Entry(progress.ProbeProgressKey, JournalActionRules.Probe.PointSigned, null, null, 0),
            Entry(progress.ProbeProgressKey, JournalActionRules.Probe.Completed, "InProgress", "Completed", 1),
            Entry(progress.ProbeProgressKey, JournalActionRules.Probe.Verified, "Completed", "Verified", 2)
        ]);

        var probes = new Mock<IProbeProgressRepository>();
        probes.Setup(x => x.GetByMemberAndProbeIdAsync(_memberKey, "probe-1", It.IsAny<CancellationToken>())).ReturnsAsync(progress);
        var points = new Mock<IProbePointProgressRepository>();
        points.Setup(x => x.GetByMemberAndProbeAsync(_memberKey, "probe-1", It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var unitOfWork = new Mock<IUnitOfWork>();
        journal.Serves(unitOfWork);
        unitOfWork.SetupGet(x => x.ProbeProgresses).Returns(probes.Object);
        unitOfWork.SetupGet(x => x.ProbePointProgresses).Returns(points.Object);
        var members = new Mock<IMembershipDirectory>();
        members.Setup(x => x.FindInYouthKurinAsync(_memberKey, It.IsAny<CancellationToken>())).ReturnsAsync(KurinPeople.In(_memberKey, _kurinKey));

        var result = await new GetProbeProgressQueryHandler(unitOfWork.Object, members.Object)
            .Handle(new GetProbeProgressQuery(_memberKey, "probe-1"), CancellationToken.None);

        Assert.Equal([progress.ProbeProgressKey], Assert.Single(journal.SubjectReads));
        Assert.Equal(["Completed", "Verified"], result.Data!.AuditTrail.Select(item => item.Action));
    }
}

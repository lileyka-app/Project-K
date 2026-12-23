using ProjectK.BusinessLogic.Modules.ScoreModule.Features.Entry;
using ProjectK.BusinessLogic.Modules.ScoreModule.Features.Kurin;
using ProjectK.BusinessLogic.Modules.ScoreModule.Features.Sheet;
using ProjectK.BusinessLogic.Modules.ScoreModule.Rules;
using ProjectK.BusinessLogic.Modules.ScoreModule.Services;
using ProjectK.Common.Contracts.AgendaModule;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Contracts.ScoreModule;
using ProjectK.Common.Dtos.ScoreModule;
using ProjectK.Common.Entities.AgendaModule;
using ProjectK.Common.Entities.ScoreModule;
using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Exceptions;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Models.MemberModule;
using ProjectK.Common.Models.ScoreModule;
using ProjectK.Common.Rules.JournalModule;

namespace ProjectK.BusinessLogic.Tests.ScoreModule;

/// <summary>
/// The sheet and the entries as a гуртковий суддя of «Соколи» sees them: his own гурток is his to
/// mark and score, «Леви» is not, and what someone else already put down stays theirs.
/// </summary>
public class ScoreHandlerTests
{
    private static readonly Guid Actor = Guid.NewGuid();
    private static readonly Guid Other = Guid.NewGuid();
    private static readonly Guid Kurin = Guid.NewGuid();
    private static readonly Guid Sokoly = Guid.NewGuid();
    private static readonly Guid Levy = Guid.NewGuid();
    private static readonly Guid Skhodyny = Guid.NewGuid();
    private static readonly DateTime Start = new(2026, 10, 6, 16, 0, 0, DateTimeKind.Utc);

    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2026, 10, 6, 18, 0, 0, TimeSpan.Zero));
    private readonly List<ScoreAttendance> _marks = [];
    private readonly List<ScoreEntry> _entries = [];
    private readonly List<ScoreItem> _items = [];
    private readonly List<ScoreHistory> _trail = [];
    private readonly List<ScoreNotHeldOccurrence> _notHeld = [];
    private readonly List<KurinJournalEntryModel> _journal = [];
    private readonly Mock<IJournalModule> _audit = new();
    private readonly List<KurinMembershipModel> _memberships = [];
    private readonly List<KurinMemberModel> _people = [];
    // People who stand in no kurin any more: the directory reads them only by key.
    private readonly List<MemberSummaryModel> _gone = [];
    private readonly List<AgendaResponse> _responses = [];
    private readonly AgendaItem _event;
    private readonly Mock<IUnitOfWork> _score = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IKurinModule> _tagVisibility = new();
    private readonly Mock<IKurinTagRepository> _tags = new();
    private readonly Mock<IIdentityModule> _resourceAccess = new();

    private readonly Guid _oksana;
    private readonly Guid _taras;

    public ScoreHandlerTests()
    {
        _event = new AgendaItem { AgendaItemKey = Skhodyny, KurinKey = Kurin, Kind = AgendaItemKind.Event, Title = "Сходини", StartUtc = Start, IsAllDay = false };
        _event.Assignments.Add(new AgendaAssignment { AgendaItemKey = Skhodyny, TargetType = AgendaTargetType.Group, TargetKey = Sokoly });

        _oksana = Youth("Оксана", Sokoly);
        _taras = Youth("Тарас", Levy);

        var marks = new Mock<IScoreAttendanceRepository>();
        marks.Setup(r => r.GetForKurinAsync(Kurin, It.IsAny<CancellationToken>())).ReturnsAsync(() => _marks.Where(m => !m.IsRemoved).ToList());
        marks.Setup(r => r.GetStandingAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid m, Guid e, DateTime o, CancellationToken _) =>
                _marks.FirstOrDefault(x => x.MembershipKey == m && x.AgendaItemKey == e && x.OccurrenceStartUtc == o && !x.IsRemoved));
        marks.Setup(r => r.AnyAtOccurrenceAsync(It.IsAny<Guid>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid e, DateTime o, CancellationToken _) => _marks.Any(x => x.AgendaItemKey == e && x.OccurrenceStartUtc == o && !x.IsRemoved));
        marks.Setup(r => r.Create(It.IsAny<ScoreAttendance>(), It.IsAny<CancellationToken>())).Callback<ScoreAttendance, CancellationToken>((m, _) => _marks.Add(m));

        var entries = new Mock<IScoreEntryRepository>();
        entries.Setup(r => r.GetForKurinAsync(Kurin, It.IsAny<CancellationToken>())).ReturnsAsync(() => _entries.Where(e => !e.IsDeleted).ToList());
        entries.Setup(r => r.GetByKeyAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Guid k, CancellationToken _) => _entries.FirstOrDefault(e => e.ScoreEntryKey == k));
        entries.Setup(r => r.Create(It.IsAny<ScoreEntry>(), It.IsAny<CancellationToken>())).Callback<ScoreEntry, CancellationToken>((e, _) => _entries.Add(e));

        var items = new Mock<IScoreItemRepository>();
        items.Setup(r => r.GetForKurinAsync(Kurin, It.IsAny<CancellationToken>())).ReturnsAsync(() => _items);
        var trail = new Mock<IScoreHistoryRepository>();
        trail.Setup(r => r.Create(It.IsAny<ScoreHistory>(), It.IsAny<CancellationToken>())).Callback<ScoreHistory, CancellationToken>((e, _) => _trail.Add(e));

        _score.SetupGet(s => s.ScoreAttendances).Returns(marks.Object);
        _score.SetupGet(s => s.ScoreEntries).Returns(entries.Object);
        _score.SetupGet(s => s.ScoreItems).Returns(items.Object);
        _score.SetupGet(s => s.ScoreHistory).Returns(trail.Object);
        var notHeld = new Mock<IScoreNotHeldOccurrenceRepository>();
        notHeld.Setup(r => r.FindAsync(It.IsAny<Guid>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid e, DateTime o, CancellationToken _) => _notHeld.FirstOrDefault(n => n.AgendaItemKey == e && n.OccurrenceStartUtc == o));
        notHeld.Setup(r => r.Create(It.IsAny<ScoreNotHeldOccurrence>(), It.IsAny<CancellationToken>())).Callback<ScoreNotHeldOccurrence, CancellationToken>((n, _) => _notHeld.Add(n));
        notHeld.Setup(r => r.Delete(It.IsAny<ScoreNotHeldOccurrence>(), It.IsAny<CancellationToken>())).Callback<ScoreNotHeldOccurrence, CancellationToken>((n, _) => _notHeld.Remove(n));
        _score.SetupGet(s => s.ScoreNotHeldOccurrences).Returns(notHeld.Object);
        _audit.Setup(a => a.RecordAsync(It.IsAny<KurinJournalEntryModel>(), It.IsAny<CancellationToken>())).Callback<KurinJournalEntryModel, CancellationToken>((r, _) => _journal.Add(r)).Returns(Task.CompletedTask);
        _score.SetupGet(s => s.KurinScoreSettings).Returns(Empty<IKurinScoreSettingsRepository>(r => r.Setup(x => x.GetForKurinAsync(Kurin, It.IsAny<CancellationToken>())).ReturnsAsync((KurinScoreSettings?)null)));
        _score.SetupGet(s => s.ScoreRules).Returns(Empty<IScoreRuleRepository>(r => r.Setup(x => x.GetForKurinAsync(Kurin, It.IsAny<CancellationToken>())).ReturnsAsync([])));
        _score.SetupGet(s => s.ScoreAttendanceRates).Returns(Empty<IScoreAttendanceRateRepository>(r => r.Setup(x => x.GetForKurinAsync(Kurin, It.IsAny<CancellationToken>())).ReturnsAsync([])));
        _score.SetupGet(s => s.ScoreStages).Returns(Empty<IScoreStageRepository>(r => r.Setup(x => x.GetForKurinAsync(Kurin, It.IsAny<CancellationToken>())).ReturnsAsync([])));
        _score.SetupGet(s => s.ScoreGroupMoves).Returns(Empty<IScoreGroupMoveRepository>(r => r.Setup(x => x.GetForKurinAsync(Kurin, It.IsAny<CancellationToken>())).ReturnsAsync([])));

        var groups = new Mock<IGroupRepository>();
        groups.Setup(g => g.GetAllAsync(Kurin, It.IsAny<CancellationToken>())).ReturnsAsync(
        [
            new Group("Соколи", Kurin, null) { GroupKey = Sokoly },
            new Group("Леви", Kurin, null) { GroupKey = Levy }
        ]);
        var agenda = new Mock<IAgendaItemRepository>();
        agenda.Setup(a => a.GetByKeyWithAssignmentsAsync(Skhodyny, It.IsAny<CancellationToken>())).ReturnsAsync(_event);
        agenda.Setup(a => a.GetByKeyAsync(Skhodyny, It.IsAny<CancellationToken>())).ReturnsAsync(_event);
        agenda.Setup(a => a.GetCategoryKeysAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<Guid> keys, CancellationToken _) =>
                keys.Where(k => k == Skhodyny).ToDictionary(k => k, _ => _event.AgendaCategoryKey));
        var responses = new Mock<IAgendaResponseRepository>();
        responses.Setup(r => r.GetForItemAsync(Skhodyny, It.IsAny<DateTime?>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _responses);
        _unitOfWork.SetupGet(u => u.Groups).Returns(groups.Object);
        _unitOfWork.SetupGet(u => u.AgendaItems).Returns(agenda.Object);
        _unitOfWork.SetupGet(u => u.AgendaResponses).Returns(responses.Object);
        _unitOfWork.SetupGet(u => u.AgendaCategories).Returns(new Mock<IAgendaCategoryRepository>().Object);
        _unitOfWork.SetupGet(u => u.KurinTags).Returns(_tags.Object);

        // A гуртковий суддя of Соколи: Соколи yes, Леви no, the whole kurin no.
        _resourceAccess.Setup(r => r.CheckAccessAsync(ResourceType.GroupScore, It.IsAny<ResourceAction>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ResourceType _, ResourceAction _, Guid key, CancellationToken _) => key == Sokoly ? ResourceAccessDecisionModel.Allow() : ResourceAccessDecisionModel.Deny("not yours"));
        _resourceAccess.Setup(r => r.CheckAccessAsync(It.IsAny<ResourceType>(), It.IsAny<ResourceAction>(), It.IsAny<ResourceType>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ResourceAccessDecisionModel.Deny("not yours"));
        _resourceAccess.Setup(r => r.CheckAccessAsync(ResourceType.KurinScore, ResourceAction.Manage, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ResourceAccessDecisionModel.Deny("not yours"));
    }

    private static TRepo Empty<TRepo>(Action<Mock<TRepo>> setup) where TRepo : class
    {
        var mock = new Mock<TRepo>();
        setup(mock);
        return mock.Object;
    }

    private Guid Youth(string name, Guid? group)
    {
        var membership = Guid.NewGuid();
        var member = Guid.NewGuid();
        _memberships.Add(new KurinMembershipModel(membership, member, group, MembershipKind.Youth, new DateTime(2025, 9, 1, 0, 0, 0, DateTimeKind.Utc), null));
        _people.Add(KurinPeople.Of(member, Guid.NewGuid(), Kurin, group, name, "Пластун", $"{name}@x", null));
        return membership;
    }

    private ScoreAccessService Access()
    {
        var user = new Mock<ICurrentUserContext>();
        user.SetupGet(u => u.UserId).Returns(Actor);
        user.SetupGet(u => u.KurinKey).Returns(Kurin);
        return new ScoreAccessService(user.Object, _resourceAccess.Object);
    }

    private static ICurrentUserContext User()
    {
        var user = new Mock<ICurrentUserContext>();
        user.SetupGet(u => u.UserId).Returns(Actor);
        user.SetupGet(u => u.KurinKey).Returns(Kurin);
        return user.Object;
    }

    private IKurinModule Memberships()
    {
        _tagVisibility.Setup(d => d.GetInKurinAsync(Kurin, It.IsAny<CancellationToken>())).ReturnsAsync(() => _memberships);
        _tagVisibility.Setup(d => d.GetMembersInKurinAsync(Kurin, It.IsAny<CancellationToken>())).ReturnsAsync(() => _people);
        return _tagVisibility.Object;
    }

    private static IScoreFactService NoFacts()
    {
        IReadOnlyList<ScoreFactModel> none = [];
        return Mock.Of<IScoreFactService>(f => f.ForKurinAsync(Kurin, It.IsAny<CancellationToken>()) == Task.FromResult(none));
    }

    private KurinScoreService Books()
    {
        var members = new Mock<IMemberModule>();
        members.Setup(m => m.GetByKeysAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<Guid> keys, CancellationToken _) => _gone.Where(p => keys.Contains(p.MemberKey)).ToList());
        return new KurinScoreService(_score.Object, Agendas.Over(_unitOfWork.Object), KurinDirectories.Over(_unitOfWork.Object, Memberships()), members.Object, NoFacts(), _time);
    }

    private MarkAttendanceCommandHandler Marker() => new(Access(), _score.Object, Agendas.Over(_unitOfWork.Object), Memberships(), Books(), User(), _time, Mock.Of<IKraiModule>(), _audit.Object, new ScoreHistoryService(_score.Object));

    private CreateScoreEntryCommandHandler Giver() => new(Access(), Books(), _score.Object, Agendas.Over(_unitOfWork.Object), User(), _time, Mock.Of<IKraiModule>(), new ScoreHistoryService(_score.Object));

    private static MarkAttendanceCommand MarkCommand(params Guid[] keys) =>
        new(Kurin, Skhodyny, Start, new MarkAttendanceRequest { MembershipKeys = keys });

    [Fact]
    public async Task TheSheet_SaysWhoAnswered_WhoWasAimedAt_AndWhoIsMine()
    {
        var oksanaUser = _people.Single(p => p.Person.FirstName == "Оксана").UserKey!.Value;
        _responses.Add(new AgendaResponse { AgendaItemKey = Skhodyny, UserKey = oksanaUser, Status = AgendaResponseStatus.Going });

        var result = await new GetAttendanceSheetQueryHandler(Access(), Books(), Agendas.Over(_unitOfWork.Object), Mock.Of<IKraiModule>(), KurinDirectories.TagsOver(_unitOfWork.Object, _tagVisibility.Object))
            .Handle(new GetAttendanceSheetQuery(Kurin, Skhodyny, Start), CancellationToken.None);

        result.Type.Should().Be(ResultType.Success);
        var oksana = result.Data!.People.Single(p => p.MembershipKey == _oksana);
        var taras = result.Data.People.Single(p => p.MembershipKey == _taras);
        oksana.Should().BeEquivalentTo(new { Rsvp = AgendaResponseStatus.Going, IsAssigned = true, CanScore = true });
        taras.Should().BeEquivalentTo(new { Rsvp = (AgendaResponseStatus?)null, IsAssigned = false, CanScore = false });
    }

    /// <summary>
    /// Whoever carries a tag the event is aimed at counts as aimed at — but only on a sheet whose reader
    /// may see that person's tags; otherwise the flag would tell a гурток's провід who carries what elsewhere.
    /// </summary>
    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public async Task TheSheet_CountsTagCarriersAsAimedAt_OnlyWhereTheReaderSeesTags(bool readerSeesTags, bool tarasAimedAt)
    {
        var novices = Guid.NewGuid();
        var tarasMember = _memberships.Single(m => m.MembershipKey == _taras).MemberKey;
        _event.Assignments.Add(new AgendaAssignment { AgendaItemKey = Skhodyny, TargetType = AgendaTargetType.Tag, TargetKey = novices });
        _tags.Setup(t => t.GetMemberKeysAsync(novices, It.IsAny<CancellationToken>())).ReturnsAsync([tarasMember]);
        _tagVisibility.Setup(v => v.ShowsTagsOfAsync(Kurin, It.IsAny<CancellationToken>())).ReturnsAsync((_, _) => readerSeesTags);

        var result = await new GetAttendanceSheetQueryHandler(Access(), Books(), Agendas.Over(_unitOfWork.Object), Mock.Of<IKraiModule>(), KurinDirectories.TagsOver(_unitOfWork.Object, _tagVisibility.Object))
            .Handle(new GetAttendanceSheetQuery(Kurin, Skhodyny, Start), CancellationToken.None);

        result.Data!.People.Single(p => p.MembershipKey == _taras).IsAssigned.Should().Be(tarasAimedAt);
    }

    private GetKurinScoreQueryHandler TableReader(Ulad branch)
    {
        var kurins = new Mock<IKurinRepository>();
        kurins.Setup(k => k.GetByKeyAsync(Kurin, It.IsAny<CancellationToken>())).ReturnsAsync(new Kurin(1, branch) { KurinKey = Kurin });
        _unitOfWork.SetupGet(u => u.Kurins).Returns(kurins.Object);
        return new GetKurinScoreQueryHandler(Access(), Books(), _resourceAccess.Object, KurinDirectories.Over(_unitOfWork.Object, _tagVisibility.Object));
    }

    [Fact]
    public async Task TheTable_OfASeniorKurin_IsItsPeople()
    {
        var noGroups = new Mock<IGroupRepository>();
        noGroups.Setup(g => g.GetAllAsync(Kurin, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _unitOfWork.SetupGet(u => u.Groups).Returns(noGroups.Object);
        _memberships.Clear();
        _people.Clear();
        var olena = Youth("Олена", null);
        var petro = Youth("Петро", null);
        _entries.Add(new ScoreEntry { KurinKey = Kurin, MembershipKey = petro, Points = 5, OccurredOn = new DateOnly(2026, 10, 1) });

        var result = await TableReader(Ulad.USP).Handle(new GetKurinScoreQuery(Kurin, new ScorePeriodRequest()), CancellationToken.None);

        result.Type.Should().Be(ResultType.Success);
        result.Data!.HasGroups.Should().BeFalse();
        result.Data.Groups.Should().BeEmpty();
        result.Data.People.Select(p => (p.MembershipKey, p.Total)).Should().Equal((petro, 5), (olena, 0));
    }

    [Fact]
    public async Task TheTable_OfAYouthKurin_IsItsGroups_WithoutPeople()
    {
        var result = await TableReader(Ulad.UPYu).Handle(new GetKurinScoreQuery(Kurin, new ScorePeriodRequest()), CancellationToken.None);

        result.Data!.HasGroups.Should().BeTrue();
        result.Data.Groups.Should().HaveCount(2);
        result.Data.People.Should().BeEmpty();
    }

    [Fact]
    public async Task TheSheet_IsNotForSomeoneWhoScoresNowhere()
    {
        _resourceAccess.Setup(r => r.CheckAccessAsync(ResourceType.GroupScore, It.IsAny<ResourceAction>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ResourceAccessDecisionModel.Deny("youth"));

        var result = await new GetAttendanceSheetQueryHandler(Access(), Books(), Agendas.Over(_unitOfWork.Object), Mock.Of<IKraiModule>(), KurinDirectories.TagsOver(_unitOfWork.Object, _tagVisibility.Object))
            .Handle(new GetAttendanceSheetQuery(Kurin, Skhodyny, Start), CancellationToken.None);

        result.Type.Should().Be(ResultType.Forbidden);
    }

    [Fact]
    public async Task ADayTheSeriesDoesNotMeet_IsNothing()
    {
        var result = await Marker().Handle(
            new MarkAttendanceCommand(Kurin, Skhodyny, Start.AddDays(1), new MarkAttendanceRequest { MembershipKeys = [_oksana] }),
            CancellationToken.None);

        result.Type.Should().Be(ResultType.NotFound);
        _marks.Should().BeEmpty();
    }

    [Fact]
    public async Task Marking_WritesTheMark_AndItsTrail()
    {
        var result = await Marker().Handle(MarkCommand(_oksana), CancellationToken.None);

        result.Type.Should().Be(ResultType.Success);
        result.Data!.Single().Outcome.Should().Be("Marked");
        _marks.Should().ContainSingle().Which.Should().BeEquivalentTo(new { MembershipKey = _oksana, AgendaItemKey = Skhodyny, OccurrenceStartUtc = Start, MarkedByUserKey = (Guid?)Actor });
        _trail.Should().ContainSingle(t => t.Subject == ScoreEntryRules.Attendance && t.Action == ScoreEntryRules.Created);
        _score.Verify(s => s.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once());
    }

    // The second суддя does not overwrite the first: the mark is one, and the result says whose.
    [Fact]
    public async Task SomeoneAlreadyMarked_StaysMarkedByWhoeverDidIt()
    {
        _marks.Add(new ScoreAttendance { KurinKey = Kurin, MembershipKey = _oksana, AgendaItemKey = Skhodyny, OccurrenceStartUtc = Start, MarkedByUserKey = Other, MarkedAtUtc = Start });

        var result = await Marker().Handle(MarkCommand(_oksana), CancellationToken.None);

        result.Data!.Single().Outcome.Should().Be("AlreadyMarked");
        _marks.Should().ContainSingle().Which.MarkedByUserKey.Should().Be(Other);
    }

    [Fact]
    public async Task AnotherGurtoksYouth_IsNotMineToMark()
    {
        var result = await Marker().Handle(MarkCommand(_oksana, _taras), CancellationToken.None);

        result.Type.Should().Be(ResultType.Forbidden);
        _score.Verify(s => s.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never());
    }

    private SetOccurrenceNotHeldCommandHandler NotHeldSetter() =>
        new(Access(), _score.Object, Agendas.Over(_unitOfWork.Object), KurinDirectories.Over(_unitOfWork.Object, _tagVisibility.Object), User(), _time, Mock.Of<IKraiModule>(), _audit.Object);

    [Fact]
    public async Task NotHeld_IsSaid_ByWhoeverMarksSomewhere_AndJournalled()
    {
        var result = await NotHeldSetter().Handle(new SetOccurrenceNotHeldCommand(Kurin, Skhodyny, Start, true), CancellationToken.None);

        result.Type.Should().Be(ResultType.Success);
        _notHeld.Should().ContainSingle().Which.Should().BeEquivalentTo(new { KurinKey = Kurin, AgendaItemKey = Skhodyny, OccurrenceStartUtc = Start, MarkedByUserKey = (Guid?)Actor });
        _journal.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            Area = JournalArea.Agenda,
            Action = JournalActionRules.Agenda.OccurrenceNotHeld,
            SubjectKey = Skhodyny,
            SubjectLabel = "Сходини · 06.10.2026"
        });
        _score.Verify(s => s.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact]
    public async Task NotHeld_IsNotForSomeoneWhoMarksNowhere()
    {
        _resourceAccess.Setup(r => r.CheckAccessAsync(ResourceType.GroupScore, It.IsAny<ResourceAction>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ResourceAccessDecisionModel.Deny("youth"));

        var result = await NotHeldSetter().Handle(new SetOccurrenceNotHeldCommand(Kurin, Skhodyny, Start, true), CancellationToken.None);

        result.Type.Should().Be(ResultType.Forbidden);
        _notHeld.Should().BeEmpty();
    }

    /// <summary>
    /// «Сходин не було» speaks for everyone the event was for: a гуртковий of Соколи says it for Соколи,
    /// not for the whole kurin, nor for a meeting Соколи share with Леви.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task NotHeld_IsForWhoeverMarksEveryoneTheEventWasFor(bool aimedAtKurin)
    {
        _event.Assignments.Clear();
        if (aimedAtKurin)
        {
            _event.Assignments.Add(new AgendaAssignment { AgendaItemKey = Skhodyny, TargetType = AgendaTargetType.Kurin, TargetKey = Kurin });
        }
        else
        {
            _event.Assignments.Add(new AgendaAssignment { AgendaItemKey = Skhodyny, TargetType = AgendaTargetType.Group, TargetKey = Sokoly });
            _event.Assignments.Add(new AgendaAssignment { AgendaItemKey = Skhodyny, TargetType = AgendaTargetType.Group, TargetKey = Levy });
        }

        var result = await NotHeldSetter().Handle(new SetOccurrenceNotHeldCommand(Kurin, Skhodyny, Start, true), CancellationToken.None);

        result.Type.Should().Be(ResultType.Forbidden);
        _notHeld.Should().BeEmpty();
    }

    [Fact]
    public async Task NotHeld_OnADayTheSeriesDoesNotMeet_IsNothing()
    {
        var result = await NotHeldSetter().Handle(new SetOccurrenceNotHeldCommand(Kurin, Skhodyny, Start.AddDays(1), true), CancellationToken.None);

        result.Type.Should().Be(ResultType.NotFound);
    }

    [Fact]
    public async Task NotHeld_IsRefused_WhileSomeoneIsMarkedPresent()
    {
        _marks.Add(new ScoreAttendance { KurinKey = Kurin, MembershipKey = _oksana, AgendaItemKey = Skhodyny, OccurrenceStartUtc = Start, MarkedByUserKey = Other, MarkedAtUtc = Start });

        var result = await NotHeldSetter().Handle(new SetOccurrenceNotHeldCommand(Kurin, Skhodyny, Start, true), CancellationToken.None);

        result.Type.Should().Be(ResultType.Conflict);
        result.ErrorCode.Should().Be("OccurrenceHasAttendance");
        _notHeld.Should().BeEmpty();
    }

    [Fact]
    public async Task NotHeld_TakenBack_RemovesIt_AndSaysSo()
    {
        _notHeld.Add(new ScoreNotHeldOccurrence { KurinKey = Kurin, AgendaItemKey = Skhodyny, OccurrenceStartUtc = Start, MarkedByUserKey = Other });

        var result = await NotHeldSetter().Handle(new SetOccurrenceNotHeldCommand(Kurin, Skhodyny, Start, false), CancellationToken.None);

        result.Type.Should().Be(ResultType.Success);
        _notHeld.Should().BeEmpty();
        _journal.Should().ContainSingle().Which.Action.Should().Be(JournalActionRules.Agenda.OccurrenceHeld);
    }

    [Fact]
    public async Task NotHeld_AskedAgain_ChangesNothing()
    {
        await NotHeldSetter().Handle(new SetOccurrenceNotHeldCommand(Kurin, Skhodyny, Start, false), CancellationToken.None);
        await NotHeldSetter().Handle(new SetOccurrenceNotHeldCommand(Kurin, Skhodyny, Start, true), CancellationToken.None);
        await NotHeldSetter().Handle(new SetOccurrenceNotHeldCommand(Kurin, Skhodyny, Start, true), CancellationToken.None);

        _notHeld.Should().ContainSingle();
        _journal.Should().ContainSingle();
    }

    // A meeting someone was at took place: the first mark takes «did not take place» back.
    [Fact]
    public async Task Marking_ANotHeldOccurrence_TakesNotHeldBack()
    {
        _notHeld.Add(new ScoreNotHeldOccurrence { KurinKey = Kurin, AgendaItemKey = Skhodyny, OccurrenceStartUtc = Start, MarkedByUserKey = Other });

        var result = await Marker().Handle(MarkCommand(_oksana), CancellationToken.None);

        result.Type.Should().Be(ResultType.Success);
        _marks.Should().ContainSingle();
        _notHeld.Should().BeEmpty();
        _journal.Should().ContainSingle().Which.Action.Should().Be(JournalActionRules.Agenda.OccurrenceHeld);
    }

    [Fact]
    public async Task TheSheet_SaysWhoSaidItDidNotTakePlace()
    {
        _notHeld.Add(new ScoreNotHeldOccurrence { KurinKey = Kurin, AgendaItemKey = Skhodyny, OccurrenceStartUtc = Start, MarkedByUserKey = Actor, MarkedAtUtc = Start });

        var result = await new GetAttendanceSheetQueryHandler(Access(), Books(), Agendas.Over(_unitOfWork.Object), Mock.Of<IKraiModule>(), KurinDirectories.TagsOver(_unitOfWork.Object, _tagVisibility.Object))
            .Handle(new GetAttendanceSheetQuery(Kurin, Skhodyny, Start), CancellationToken.None);

        result.Data!.NotHeld.Should().NotBeNull();
        result.Data.NotHeld.MarkedAtUtc.Should().Be(Start);
    }

    [Fact]
    public async Task APosition_CopiesItsPoints_AndIsGivenOnceAtAnEvent()
    {
        var odnostriy = new ScoreItem { KurinKey = Kurin, Name = "Однострій", Points = 1 };
        _items.Add(odnostriy);
        var request = new UpsertScoreEntryRequest { MembershipKey = _oksana, ScoreItemKey = odnostriy.ScoreItemKey, AgendaItemKey = Skhodyny, OccurrenceStartUtc = Start, OccurredOn = new DateOnly(2026, 10, 6) };

        var first = await Giver().Handle(new CreateScoreEntryCommand(Kurin, request), CancellationToken.None);
        var second = await Giver().Handle(new CreateScoreEntryCommand(Kurin, request), CancellationToken.None);

        first.Type.Should().Be(ResultType.Created);
        _entries.Should().ContainSingle().Which.Points.Should().Be(1);
        second.Type.Should().Be(ResultType.Conflict);
    }

    // Two judges give the same position at once: the unique index catches the slower one, which
    // must hear the same 409 the preflight check gives, not a 500.
    [Fact]
    public async Task APositionGivenMeanwhile_IsAConflict_NotAnError()
    {
        var odnostriy = new ScoreItem { KurinKey = Kurin, Name = "Однострій", Points = 1 };
        _items.Add(odnostriy);
        _score.Setup(s => s.SaveChangesAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new DuplicateRowException(new InvalidOperationException()));
        var request = new UpsertScoreEntryRequest { MembershipKey = _oksana, ScoreItemKey = odnostriy.ScoreItemKey, AgendaItemKey = Skhodyny, OccurrenceStartUtc = Start, OccurredOn = new DateOnly(2026, 10, 6) };

        var result = await Giver().Handle(new CreateScoreEntryCommand(Kurin, request), CancellationToken.None);

        result.Type.Should().Be(ResultType.Conflict);
        result.ErrorCode.Should().Be("ItemAlreadyGiven");
    }

    // Two judges mark the same youth at once. The slower save fails on the unique index; its second
    // pass sees the other judge's mark and says so instead of failing the whole sheet.
    [Fact]
    public async Task AMarkMadeMeanwhile_IsAlreadyMarked_NotAnError()
    {
        var saves = 0;
        _score.Setup(s => s.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(() =>
        {
            if (++saves > 1)
            {
                return Task.FromResult(1);
            }

            _marks.Clear();
            _marks.Add(new ScoreAttendance { KurinKey = Kurin, MembershipKey = _oksana, AgendaItemKey = Skhodyny, OccurrenceStartUtc = Start, MarkedByUserKey = Guid.NewGuid() });
            throw new DuplicateRowException(new InvalidOperationException());
        });

        var result = await Marker().Handle(MarkCommand(_oksana), CancellationToken.None);

        result.Type.Should().Be(ResultType.Success);
        result.Data.Should().ContainSingle().Which.Outcome.Should().Be("AlreadyMarked");
    }

    // A youth who left keeps the гурток they left from: what they earned before leaving still
    // counts for it, and so do the days they were there.
    [Fact]
    public async Task AYouthWhoLeft_KeepsWhatTheyEarned_ForTheirGurtok()
    {
        var left = Guid.NewGuid();
        var member = Guid.NewGuid();
        _memberships.Add(new KurinMembershipModel(left, member, Sokoly, MembershipKind.Youth, new DateTime(2025, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 10, 3, 0, 0, 0, DateTimeKind.Utc)));
        _people.Add(KurinPeople.Of(member, Guid.NewGuid(), Kurin, Sokoly, "Ярема", "Пластун", "yarema@x", null));
        _entries.Add(new ScoreEntry { KurinKey = Kurin, MembershipKey = left, Points = 4, Reason = "ватра", OccurredOn = new DateOnly(2026, 10, 1) });

        var book = await Books().OpenAsync(Kurin, CancellationToken.None);
        var sokoly = book.Ledger.Groups(new ScorePeriodModel(new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 6)), [Sokoly, Levy])
            .Single(g => g.GroupKey == Sokoly);

        sokoly.YouthPoints.Should().Be(4);
        sokoly.YouthCount.Should().BeGreaterThan(1, "the youth who left counts for the days before leaving");
    }

    // The kurin's people are only those who stand in it now; someone who left is read by key so
    // their row in the гурток's table keeps a name.
    [Fact]
    public async Task AYouthWhoLeft_IsStillNamed()
    {
        var left = Guid.NewGuid();
        var member = Guid.NewGuid();
        _memberships.Add(new KurinMembershipModel(left, member, Sokoly, MembershipKind.Youth, new DateTime(2025, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 10, 3, 0, 0, 0, DateTimeKind.Utc)));
        _gone.Add(new MemberSummaryModel(member, null, "Ярема", "Пластун", "yarema@x", null));

        var book = await Books().OpenAsync(Kurin, CancellationToken.None);

        book.NameOfMembership(left).Should().Be("Ярема Пластун");
        book.CurrentYouths().Should().NotContain(y => y.Membership.MembershipKey == left);
    }

    [Fact]
    public async Task AFreeEntry_MayBeGivenAgain()
    {
        var request = new UpsertScoreEntryRequest { MembershipKey = _oksana, Points = 2, Reason = "ватра", AgendaItemKey = Skhodyny, OccurrenceStartUtc = Start, OccurredOn = new DateOnly(2026, 10, 6) };

        await Giver().Handle(new CreateScoreEntryCommand(Kurin, request), CancellationToken.None);
        var second = await Giver().Handle(new CreateScoreEntryCommand(Kurin, request), CancellationToken.None);

        second.Type.Should().Be(ResultType.Created);
        _entries.Should().HaveCount(2);
    }

    [Fact]
    public async Task PointsToAGurtok_NeedTheRightToScoreIt()
    {
        var mine = await Giver().Handle(new CreateScoreEntryCommand(Kurin, new UpsertScoreEntryRequest { GroupKey = Sokoly, Points = 5, Reason = "виступ", OccurredOn = new DateOnly(2026, 10, 6) }), CancellationToken.None);
        var theirs = await Giver().Handle(new CreateScoreEntryCommand(Kurin, new UpsertScoreEntryRequest { GroupKey = Levy, Points = 5, Reason = "виступ", OccurredOn = new DateOnly(2026, 10, 6) }), CancellationToken.None);

        mine.Type.Should().Be(ResultType.Created);
        theirs.Type.Should().Be(ResultType.Forbidden);
    }

    [Theory]
    [InlineData(true, false, false, "both a person and a гурток")]
    [InlineData(false, true, false, "nobody")]
    [InlineData(true, true, true, "a position and an amount both missing")]
    public void TheShape_IsChecked(bool person, bool noGroup, bool noPoints, string because)
    {
        var request = new UpsertScoreEntryRequest
        {
            MembershipKey = person ? _oksana : null,
            GroupKey = noGroup ? null : Sokoly,
            Points = noPoints ? null : 3,
            Reason = noPoints ? null : "x",
            OccurredOn = new DateOnly(2026, 10, 6)
        };

        new CreateScoreEntryCommandValidator(_time).Validate(new CreateScoreEntryCommand(Guid.NewGuid(), request)).IsValid.Should().BeFalse(because);
    }
}

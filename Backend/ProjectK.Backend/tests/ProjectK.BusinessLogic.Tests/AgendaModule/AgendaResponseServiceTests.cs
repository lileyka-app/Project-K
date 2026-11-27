using FluentAssertions;
using Moq;
using ProjectK.BusinessLogic.Modules.AgendaModule.Services;
using ProjectK.Common.Contracts.AgendaModule;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.AgendaModule;
using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Models.AgendaModule;

namespace ProjectK.BusinessLogic.Tests.AgendaModule;

public class AgendaResponseServiceTests
{
    private static readonly DateTime Now = new(2026, 10, 9, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Monday = new(2026, 10, 12, 16, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<IAgendaResponseRepository> _responses = new();
    private readonly List<AgendaResponse> _rows = [];
    private readonly AgendaItem _item = new() { AgendaItemKey = Guid.NewGuid(), Kind = AgendaItemKind.Event };
    private readonly Guid _user = Guid.NewGuid();

    public AgendaResponseServiceTests()
    {
        _uow.Setup(u => u.AgendaResponses).Returns(_responses.Object);
        // The fake repository answers by the same (item, user, occurrence) key the real one does.
        _responses.Setup(r => r.GetForItemAndUserAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid item, Guid user, DateTime? occurrence, CancellationToken _) =>
                _rows.FirstOrDefault(x => x.AgendaItemKey == item && x.UserKey == user && x.OccurrenceStartUtc == occurrence));
        _responses.Setup(r => r.Create(It.IsAny<AgendaResponse>(), It.IsAny<CancellationToken>()))
            .Callback((AgendaResponse row, CancellationToken _) => _rows.Add(row));
    }

    [Fact]
    public async Task FirstAnswer_OnAnOccurrence_CreatesARowKeyedByIt()
    {
        await new AgendaResponseService(_uow.Object, Mock.Of<IKraiModule>()).UpsertAsync(_item.AgendaItemKey, _user, Monday, AgendaResponseStatus.Going, Now, default);

        _rows.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            AgendaItemKey = _item.AgendaItemKey,
            UserKey = _user,
            OccurrenceStartUtc = (DateTime?)Monday,
            Status = AgendaResponseStatus.Going,
            RespondedAtUtc = Now
        });
    }

    [Fact]
    public async Task AnswersOnTwoOccurrences_AreTwoRows_NotOneOverwritten()
    {
        await new AgendaResponseService(_uow.Object, Mock.Of<IKraiModule>()).UpsertAsync(_item.AgendaItemKey, _user, Monday, AgendaResponseStatus.Going, Now, default);
        await new AgendaResponseService(_uow.Object, Mock.Of<IKraiModule>()).UpsertAsync(_item.AgendaItemKey, _user, Monday.AddDays(7), AgendaResponseStatus.NotGoing, Now.AddMinutes(1), default);

        _rows.Should().HaveCount(2);
        _rows.Single(r => r.OccurrenceStartUtc == Monday).Status.Should().Be(AgendaResponseStatus.Going);
        _rows.Single(r => r.OccurrenceStartUtc == Monday.AddDays(7)).Status.Should().Be(AgendaResponseStatus.NotGoing);
        _responses.Verify(r => r.Update(It.IsAny<AgendaResponse>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ChangingTheAnswer_OnTheSameOccurrence_RetimesThatRowOnly()
    {
        await new AgendaResponseService(_uow.Object, Mock.Of<IKraiModule>()).UpsertAsync(_item.AgendaItemKey, _user, Monday, AgendaResponseStatus.Maybe, Now, default);
        await new AgendaResponseService(_uow.Object, Mock.Of<IKraiModule>()).UpsertAsync(_item.AgendaItemKey, _user, Monday.AddDays(7), AgendaResponseStatus.Maybe, Now, default);

        await new AgendaResponseService(_uow.Object, Mock.Of<IKraiModule>()).UpsertAsync(_item.AgendaItemKey, _user, Monday, AgendaResponseStatus.Going, Now.AddHours(1), default);

        _rows.Should().HaveCount(2);
        var changed = _rows.Single(r => r.OccurrenceStartUtc == Monday);
        changed.Status.Should().Be(AgendaResponseStatus.Going);
        changed.RespondedAtUtc.Should().Be(Now.AddHours(1));
        _rows.Single(r => r.OccurrenceStartUtc == Monday.AddDays(7)).Status.Should().Be(AgendaResponseStatus.Maybe);
        _responses.Verify(r => r.Update(changed, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RepeatingTheSameAnswer_TouchesNothing()
    {
        await new AgendaResponseService(_uow.Object, Mock.Of<IKraiModule>()).UpsertAsync(_item.AgendaItemKey, _user, Monday, AgendaResponseStatus.Going, Now, default);

        await new AgendaResponseService(_uow.Object, Mock.Of<IKraiModule>()).UpsertAsync(_item.AgendaItemKey, _user, Monday, AgendaResponseStatus.Going, Now.AddHours(1), default);

        _rows.Should().ContainSingle().Which.RespondedAtUtc.Should().Be(Now);
        _responses.Verify(r => r.Update(It.IsAny<AgendaResponse>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task OneOffEvent_IsKeyedByNull()
    {
        await new AgendaResponseService(_uow.Object, Mock.Of<IKraiModule>()).UpsertAsync(_item.AgendaItemKey, _user, null, AgendaResponseStatus.Going, Now, default);
        await new AgendaResponseService(_uow.Object, Mock.Of<IKraiModule>()).UpsertAsync(_item.AgendaItemKey, _user, null, AgendaResponseStatus.NotGoing, Now.AddHours(1), default);

        _rows.Should().ContainSingle().Which.Should().BeEquivalentTo(new { OccurrenceStartUtc = (DateTime?)null, Status = AgendaResponseStatus.NotGoing });
    }

    [Fact]
    public async Task AnAnswerFromTheDashboard_IsStaged_ForAnEventItsKurinShows()
    {
        var outcome = await Answer(Viewer(_item.KurinKey, wholeKurin: true));

        outcome.Should().Be(AgendaResponseOutcome.Staged);
        _rows.Should().ContainSingle().Which.Should().BeEquivalentTo(new { _item.AgendaItemKey, UserKey = _user, OccurrenceStartUtc = (DateTime?)null });
    }

    [Fact]
    public async Task AnAnswerFromTheDashboard_IsRefused_WhereThePersonCannotSeeTheEvent()
    {
        (await Answer(Viewer(Guid.NewGuid(), wholeKurin: true))).Should().Be(AgendaResponseOutcome.NotVisible);
        (await Answer(Viewer(_item.KurinKey, wholeKurin: false))).Should().Be(AgendaResponseOutcome.NotVisible);
        _rows.Should().BeEmpty();
    }

    [Fact]
    public async Task AnAnswerFromTheDashboard_ToATask_FindsNoEvent()
    {
        _item.Kind = AgendaItemKind.Task;

        (await Answer(Viewer(_item.KurinKey, wholeKurin: true))).Should().Be(AgendaResponseOutcome.NoSuchEvent);
        _rows.Should().BeEmpty();
    }

    private Task<AgendaResponseOutcome> Answer(AgendaViewerContextModel viewer)
    {
        var items = new Mock<IAgendaItemRepository>();
        items.Setup(r => r.GetByKeyWithAssignmentsAsync(_item.AgendaItemKey, It.IsAny<CancellationToken>())).ReturnsAsync(_item);
        _uow.Setup(u => u.AgendaItems).Returns(items.Object);
        return new AgendaResponseService(_uow.Object, Mock.Of<IKraiModule>())
            .AnswerAsync([viewer], _item.AgendaItemKey, null, AgendaResponseStatus.Going, Now, default);
    }

    private AgendaViewerContextModel Viewer(Guid kurinKey, bool wholeKurin) =>
        new(kurinKey, _user, Guid.NewGuid(), null, new HashSet<Guid>(), [], CanSeeWholeKurin: wholeKurin, IsLeadership: wholeKurin);
}

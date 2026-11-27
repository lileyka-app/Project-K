using FluentAssertions;
using Moq;
using ProjectK.BusinessLogic.Modules.AgendaModule.Features.Agenda;
using ProjectK.BusinessLogic.Modules.AgendaModule.Services;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.BusinessLogic.Tests.TestHelpers;
using ProjectK.Common.Contracts.AgendaModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.AgendaModule.Requests;
using ProjectK.Common.Dtos.JournalModule;
using ProjectK.Common.Entities.AgendaModule;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Rules.JournalModule;

namespace ProjectK.BusinessLogic.Tests.AgendaModule;

public class CreateAgendaItemHandlerTests
{
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<IMembershipDirectory> _people = new();
    private readonly Mock<IAgendaAccessService> _access = new();
    private readonly Mock<ICurrentUserContext> _currentUser = new();
    private readonly Mock<IDomainEventPublisher> _events = new();
    private readonly Mock<IAgendaItemRepository> _agendaRepo = new();
    private readonly Mock<IMemberRepository> _memberRepo = new();
    private readonly CreateAgendaItemCommandHandler _handler;
    private readonly JournalRecorder _journal;

    public CreateAgendaItemHandlerTests()
    {
        _uow.Setup(u => u.AgendaItems).Returns(_agendaRepo.Object);
        _people.Setup(r => r.GetMembersInKurinAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<KurinMemberModel>());
        _people.Setup(r => r.GetMembersInKurinAsync(It.IsAny<Guid>(), It.IsAny<MemberSelectionModel>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<KurinMemberModel>());
        _uow.Setup(u => u.Groups).Returns(Mock.Of<IGroupRepository>());
        _access.Setup(a => a.CanAuthorAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _journal = new JournalRecorder(_currentUser.Object);
        _handler = new CreateAgendaItemCommandHandler(_uow.Object, _people.Object, new OfficeService(_uow.Object), KurinDirectories.Over(_uow.Object), KurinDirectories.TagsOver(_uow.Object), _access.Object, _currentUser.Object, _events.Object, _journal.Audit, new AgendaTargetNameService(_people.Object, new OfficeService(_uow.Object), KurinDirectories.Over(_uow.Object), KurinDirectories.TagsOver(_uow.Object)), new AgendaNotificationRecipientService(_people.Object, new OfficeService(_uow.Object), KurinDirectories.TagsOver(_uow.Object)));
    }

    private static CreateAgendaItemCommand CommandWith(Guid kurinKey, params AgendaTargetRequest[] targets) => new()
    {
        KurinKey = kurinKey,
        Kind = AgendaItemKind.Task,
        Title = "Прибирання",
        Targets = targets.ToList()
    };

    [Fact]
    public async Task Handle_WhenActorMissing_ReturnsUnauthorized()
    {
        _currentUser.Setup(c => c.UserId).Returns((Guid?)null);

        var result = await _handler.Handle(CommandWith(Guid.NewGuid()), default);

        result.Type.Should().Be(ResultType.Unauthorized);
        _agendaRepo.Verify(r => r.Create(It.IsAny<AgendaItem>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenAnyTargetDenied_ReturnsForbiddenAndDoesNotSave()
    {
        var kurinKey = Guid.NewGuid();
        var group = new AgendaTargetRequest { TargetType = AgendaTargetType.Group, TargetKey = Guid.NewGuid() };
        _currentUser.Setup(c => c.UserId).Returns(Guid.NewGuid());
        _access.Setup(a => a.AuthorizeTargetAsync(group, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ResourceAccessDecisionModel.Deny("Mentor has access only to assigned groups."));

        var result = await _handler.Handle(CommandWith(kurinKey, group), default);

        result.Type.Should().Be(ResultType.Forbidden);
        result.ErrorCode.Should().Be("AgendaTargetForbidden");
        _agendaRepo.Verify(r => r.Create(It.IsAny<AgendaItem>(), It.IsAny<CancellationToken>()), Times.Never);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _journal.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_RecordsWhatTheItemWasMadeWith_TargetsByName()
    {
        var kurinKey = Guid.NewGuid();
        var group = new Group("Соколи", kurinKey);
        var memberKey = Guid.NewGuid();
        var groups = new Mock<IGroupRepository>();
        groups.Setup(g => g.GetAllAsync(kurinKey, It.IsAny<CancellationToken>())).ReturnsAsync([group]);
        _uow.Setup(u => u.Groups).Returns(groups.Object);
        _people.Setup(r => r.GetMembersInKurinAsync(kurinKey, It.IsAny<MemberSelectionModel>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([KurinPeople.Of(memberKey, null, kurinKey, null, "Олесь", "Юнак", "o@x", null)]);
        _currentUser.Setup(c => c.UserId).Returns(Guid.NewGuid());
        _access.Setup(a => a.AuthorizeTargetAsync(It.IsAny<AgendaTargetRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ResourceAccessDecisionModel.Allow());
        var command = new CreateAgendaItemCommand
        {
            KurinKey = kurinKey,
            Kind = AgendaItemKind.Event,
            Title = "Табір",
            Location = "Карпати",
            StartUtc = new DateTime(2026, 8, 10, 0, 0, 0, DateTimeKind.Utc),
            EndUtc = new DateTime(2026, 8, 14, 0, 0, 0, DateTimeKind.Utc),
            Targets =
            [
                new AgendaTargetRequest { TargetType = AgendaTargetType.Member, TargetKey = memberKey },
                new AgendaTargetRequest { TargetType = AgendaTargetType.Group, TargetKey = group.GroupKey },
                new AgendaTargetRequest { TargetType = AgendaTargetType.Kurin, TargetKey = kurinKey }
            ]
        };

        var result = await _handler.Handle(command, default);

        var entry = _journal.Entries.Should().ContainSingle().Subject;
        entry.Area.Should().Be(JournalArea.Agenda);
        entry.Action.Should().Be(JournalActionRules.Agenda.Created);
        entry.KurinKey.Should().Be(kurinKey);
        entry.SubjectKey.Should().Be(result.Data);
        entry.SubjectLabel.Should().Be("Табір");
        entry.Changes.Should().Equal(
            new JournalChangeDto("title", null, "Табір"),
            new JournalChangeDto("kind", null, "Event"),
            new JournalChangeDto("start", null, "2026-08-10"),
            new JournalChangeDto("end", null, "2026-08-14"),
            new JournalChangeDto("location", null, "Карпати"),
            new JournalChangeDto("targets", null, "Весь курінь, Соколи, Олесь Юнак"));
    }

    [Fact]
    public async Task Handle_WhenAllTargetsAllowed_CreatesAndReturnsCreated()
    {
        var kurinKey = Guid.NewGuid();
        var target = new AgendaTargetRequest { TargetType = AgendaTargetType.Group, TargetKey = Guid.NewGuid() };
        _currentUser.Setup(c => c.UserId).Returns(Guid.NewGuid());
        _access.Setup(a => a.AuthorizeTargetAsync(It.IsAny<AgendaTargetRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ResourceAccessDecisionModel.Allow());

        var result = await _handler.Handle(CommandWith(kurinKey, target), default);

        result.Type.Should().Be(ResultType.Created);
        result.Data.Should().NotBe(Guid.Empty);
        _agendaRepo.Verify(r => r.Create(It.Is<AgendaItem>(a => a.KurinKey == kurinKey && a.Assignments.Count == 1), It.IsAny<CancellationToken>()), Times.Once);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // The kurin gave this person no assigning right at all: refused before any target is looked at.
    [Fact]
    public async Task Handle_WhenThePolicyLetsTheUserAssignNothing_ReturnsForbidden()
    {
        _currentUser.Setup(c => c.UserId).Returns(Guid.NewGuid());
        _access.Setup(a => a.CanAuthorAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var target = new AgendaTargetRequest { TargetType = AgendaTargetType.Group, TargetKey = Guid.NewGuid() };

        var result = await _handler.Handle(CommandWith(Guid.NewGuid(), target), default);

        result.Type.Should().Be(ResultType.Forbidden);
        result.ErrorCode.Should().Be("AgendaAuthorForbidden");
        _access.Verify(a => a.AuthorizeTargetAsync(It.IsAny<AgendaTargetRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        _agendaRepo.Verify(r => r.Create(It.IsAny<AgendaItem>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}

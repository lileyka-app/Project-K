using FluentAssertions;
using Moq;
using ProjectK.BusinessLogic.Modules.MemberModule.Services;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.Badge;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Models;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;
using ProjectK.BusinessLogic.Tests.TestHelpers;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.JournalModule;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Entities.ProbesAndBadgesModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Enums.ProbesAndBadgesModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Events.ProbesAndBadgesModule;
using ProjectK.Common.Rules.JournalModule;

namespace ProjectK.BusinessLogic.Tests.ProbesAndBadgesModule.HandlerTests;

public class SubmitBadgeProgressHandlerTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly Mock<IMemberModule> _memberDirectoryMock = new();
    private readonly Mock<IMembershipDirectory> _memberships = new();
    private readonly Mock<IBadgeProgressRepository> _badgeProgressRepositoryMock = new();
    private readonly Mock<IMentorAssignmentRepository> _mentorAssignmentRepositoryMock = new();
    private readonly Mock<ICurrentUserContext> _currentUserContextMock = new();
    private readonly Mock<IDomainEventPublisher> _eventsMock = new();
    private readonly Mock<IKurinCatalogService> _kurinCatalogMock = new();
    private readonly Mock<IBadgeCatalogService> _badges = new();
    private readonly SubmitBadgeProgressCommandHandler _handler;
    private readonly Guid _kurinKey = Guid.NewGuid();
    private readonly JournalRecorder _journal;

    public SubmitBadgeProgressHandlerTests()
    {
        _unitOfWorkMock.SetupGet(x => x.BadgeProgresses).Returns(_badgeProgressRepositoryMock.Object);
        _unitOfWorkMock.SetupGet(x => x.MentorAssignments).Returns(_mentorAssignmentRepositoryMock.Object);
        _unitOfWorkMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        _currentUserContextMock.SetupGet(x => x.UserId).Returns(Guid.NewGuid());
        _currentUserContextMock.SetupGet(x => x.Roles).Returns(new[] { "mentor" });
        _currentUserContextMock.SetupGet(x => x.KurinKey).Returns(_kurinKey);
        _badges.Setup(x => x.GetBadgeById("badge-1")).Returns(new BadgeDto("badge-1", "Велосипедист", "", "", "", "", null, "", "", "", [], [], "", []));

        _journal = new JournalRecorder(
            _currentUserContextMock.Object,
            new CurrentMemberService(_currentUserContextMock.Object, _memberDirectoryMock.Object, Mock.Of<IMembershipDirectory>()));
        _journal.Serves(_unitOfWorkMock);

        _handler = new SubmitBadgeProgressCommandHandler(
            _unitOfWorkMock.Object,
            _memberDirectoryMock.Object,
            _memberships.Object,
            _currentUserContextMock.Object,
            _eventsMock.Object,
            _kurinCatalogMock.Object,
            _journal.Audit,
            _badges.Object);

        OfferedBadges("badge-1");
    }

    private void OfferedBadges(params string[] ids)
    {
        var badges = ids.Select(id => new BadgeDto(id, id, "", "", "", "", null, "", "", "", [], [], "", [])).ToList();
        _kurinCatalogMock
            .Setup(x => x.ForAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new KurinCatalogViewModel(badges));
    }

    private Guid GivenMember(string badgeId, BadgeProgress? progress)
    {
        var memberKey = Guid.NewGuid();
        _memberships
            .Setup(x => x.FindInYouthKurinAsync(memberKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(KurinPeople.Of(memberKey, null, Guid.NewGuid(), null, "Ivan", "Petrenko", "ivan@example.com", null));
        _badgeProgressRepositoryMock
            .Setup(x => x.GetByMemberAndBadgeIdAsync(memberKey, badgeId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(progress);
        return memberKey;
    }

    [Fact]
    public async Task Handle_ShouldRefuseANewStart_OfABadgeTheKraiDoesNotOffer()
    {
        var memberKey = GivenMember("pl-badge", null);

        var result = await _handler.Handle(new SubmitBadgeProgressCommand(memberKey, "pl-badge", null), CancellationToken.None);

        result.Type.Should().Be(ResultType.BadRequest);
        result.ErrorCode.Should().Be("BadgeNotOffered");
        _badgeProgressRepositoryMock.Verify(x => x.Create(It.IsAny<BadgeProgress>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ShouldResubmit_ABadgeAlreadyInWork_EvenWhenNoLongerOffered()
    {
        var memberKey = GivenMember("pl-badge", new BadgeProgress { BadgeId = "pl-badge", Status = BadgeProgressStatus.Rejected });

        var result = await _handler.Handle(new SubmitBadgeProgressCommand(memberKey, "pl-badge", null), CancellationToken.None);

        result.Type.Should().Be(ResultType.Success);
        result.Data!.Status.Should().Be(BadgeProgressStatus.Submitted);
    }

    [Fact]
    public async Task Handle_NewSubmission_ShouldNotifyActiveGroupMentors()
    {
        var actorUserKey = Guid.NewGuid();
        var mentorUserKey = Guid.NewGuid();
        var memberKey = Guid.NewGuid();
        var groupKey = Guid.NewGuid();
        var kurinKey = Guid.NewGuid();
        var badgeId = "badge-1";

        _currentUserContextMock.SetupGet(x => x.UserId).Returns(actorUserKey);
        _memberships
            .Setup(x => x.FindInYouthKurinAsync(memberKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(KurinPeople.Of(
                memberKey, null, kurinKey, groupKey, "Ivan", "Petrenko", "ivan@example.com", null));
        _badgeProgressRepositoryMock
            .Setup(x => x.GetByMemberAndBadgeIdAsync(memberKey, badgeId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((BadgeProgress?)null);

        var result = await _handler.Handle(new SubmitBadgeProgressCommand(memberKey, badgeId, null), CancellationToken.None);

        result.Type.Should().Be(ResultType.Success);
        _eventsMock.Verify(x => x.PublishAsync(
            It.Is<BadgeProgressSubmitted>(raised =>
                raised.BadgeId == badgeId
                && raised.MemberKey == memberKey
                && raised.KurinKey == kurinKey
                && raised.GroupKey == groupKey
                && raised.ActorUserKey == actorUserKey),
            It.IsAny<CancellationToken>()),
            Times.Once);

    }

    [Fact]
    public async Task Handle_NewSubmission_ShouldRecordItInTheJournal_UnderTheBadgesTitle()
    {
        var memberKey = GivenMember("badge-1", null);
        var groupKey = Guid.NewGuid();
        _journal.Knows(memberKey, _kurinKey, groupKey, "Ivan", "Petrenko");

        await _handler.Handle(new SubmitBadgeProgressCommand(memberKey, "badge-1", "готовий"), CancellationToken.None);

        var entry = _journal.Entries.Should().ContainSingle().Subject;
        entry.Area.Should().Be(JournalArea.Badge);
        entry.Action.Should().Be(JournalActionRules.Badge.Submitted);
        entry.SubjectLabel.Should().Be("Велосипедист");
        entry.SubjectMemberName.Should().Be("Ivan Petrenko");
        entry.SubjectGroupKey.Should().Be(groupKey);
        entry.Note.Should().Be("готовий");
        entry.Changes.Should().Equal(new JournalChangeDto("status", null, "Submitted"));
    }

    [Fact]
    public async Task Handle_Resubmission_ShouldRecordTheStatusItCameFrom()
    {
        var progress = new BadgeProgress { BadgeId = "badge-1", Status = BadgeProgressStatus.Rejected };
        var memberKey = GivenMember("badge-1", progress);

        await _handler.Handle(new SubmitBadgeProgressCommand(memberKey, "badge-1", null), CancellationToken.None);

        var entry = _journal.Entries.Should().ContainSingle().Subject;
        entry.Action.Should().Be(JournalActionRules.Badge.Resubmitted);
        entry.SubjectKey.Should().Be(progress.BadgeProgressKey);
        entry.Changes.Should().Equal(new JournalChangeDto("status", "Rejected", "Submitted"));
    }
}

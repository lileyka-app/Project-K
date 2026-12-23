using ProjectK.BusinessLogic.Modules.KurinModule.Features.Membership;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Dtos.JournalModule;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Models.MemberModule;
using ProjectK.Common.Rules.JournalModule;
using MentorAssignmentEntity = ProjectK.Common.Entities.KurinModule.MentorAssignment;

namespace ProjectK.BusinessLogic.Tests.KurinModule.HandlerTests.MembershipHandlers;

/// <summary>
/// Leaving a kurin and moving between its гуртки are recorded in that kurin's journal, with the
/// гуртки named — even when whoever acted is not scoped to that kurin.
/// </summary>
public class MembershipJournalTests
{
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IMembershipRepository> _memberships = new();
    private readonly Mock<IGroupRepository> _groups = new();
    private readonly Mock<ILeadershipRepository> _leaderships = new();
    private readonly List<Office> _heldHere = [];
    private readonly Mock<IMentorAssignmentRepository> _assignments = new();
    private readonly Mock<IMemberModule> _members = new();
    private readonly Mock<ICurrentUserContext> _currentUser = new();
    private readonly JournalRecorder _journal = new(Mock.Of<ICurrentUserContext>());

    private readonly Guid _kurinKey = Guid.NewGuid();
    private readonly Group _sokoly;
    private readonly Group _orly;
    private readonly Membership _membership;

    public MembershipJournalTests()
    {
        _sokoly = new Group("Соколи", _kurinKey);
        _orly = new Group("Орли", _kurinKey);
        _membership = new Membership { MemberKey = Guid.NewGuid(), KurinKey = _kurinKey, GroupKey = _sokoly.GroupKey, JoinedAtUtc = DateTime.UtcNow.AddYears(-1) };

        _unitOfWork.SetupGet(u => u.Memberships).Returns(_memberships.Object);
        _unitOfWork.SetupGet(u => u.Groups).Returns(_groups.Object);
        _unitOfWork.SetupGet(u => u.Leaderships).Returns(_leaderships.Object);
        _unitOfWork.SetupGet(u => u.MentorAssignments).Returns(_assignments.Object);
        _unitOfWork.SetupGet(u => u.Kurins).Returns(Mock.Of<IKurinRepository>());
        _leaderships.Setup(r => r.CloseForMemberInKurinAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid _, Guid _, DateOnly on, CancellationToken _) =>
            {
                _heldHere.ForEach(office => office.EndDate = on);
                return _heldHere;
            });
        _unitOfWork.SetupGet(u => u.MembershipTransfers).Returns(NoMembershipTransfers.Repository());
        _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _memberships.Setup(r => r.GetActiveAsync(_membership.MemberKey, _kurinKey, It.IsAny<CancellationToken>())).ReturnsAsync(_membership);
        _memberships.Setup(r => r.GetRecordsForMemberAsync(_membership.MemberKey, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _groups.Setup(r => r.GetByKeyAsync(_sokoly.GroupKey, It.IsAny<CancellationToken>())).ReturnsAsync(_sokoly);
        _groups.Setup(r => r.GetByKeyAsync(_orly.GroupKey, It.IsAny<CancellationToken>())).ReturnsAsync(_orly);
        _members.Setup(d => d.FindAsync(_membership.MemberKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MemberSummaryModel(_membership.MemberKey, null, "Олесь", "Юнак", "o@x", null));
        _journal.Knows(_membership.MemberKey, _kurinKey, _sokoly.GroupKey, "Олесь", "Юнак");
    }

    private MoveToGroupCommandHandler Move() =>
        new(_unitOfWork.Object, Mock.Of<IDomainEventPublisher>(), Mock.Of<IIdentityModule>(), _members.Object, _journal.Audit, _currentUser.Object);

    private LeaveKurinCommandHandler Leave() =>
        new(_unitOfWork.Object, Mock.Of<IIdentityModule>(), _members.Object, new MembershipMoveService(_unitOfWork.Object, _journal.Audit, Mock.Of<IDomainEventPublisher>(), Mock.Of<IDuesModule>(), TimeProvider.System, Mock.Of<IMemberModule>(), Mock.Of<IBackendCacheService>()), _currentUser.Object);

    private void SignedInAsThem()
    {
        var account = Guid.NewGuid();
        _membership.UserKey = account;
        _currentUser.SetupGet(c => c.UserId).Returns(account);
    }

    [Fact]
    public async Task Leaving_IsRecordedWithTheGroupTheyLeftFrom()
    {
        await Leave().Handle(new LeaveKurinCommand(_membership.MemberKey, _kurinKey), default);

        var entry = _journal.Entries.Should().ContainSingle().Subject;
        entry.Area.Should().Be(JournalArea.Membership);
        entry.Action.Should().Be(JournalActionRules.Membership.Left);
        entry.KurinKey.Should().Be(_kurinKey);
        entry.SubjectKey.Should().Be(_membership.MembershipKey);
        entry.SubjectMemberKey.Should().Be(_membership.MemberKey);
        entry.SubjectGroupKey.Should().Be(_sokoly.GroupKey, "they are still placed there when it is recorded");
        entry.SubjectLabel.Should().Be("Олесь Юнак");
        entry.Changes.Should().Equal(
            new JournalChangeDto("kind", "Youth", null),
            new JournalChangeDto("group", "Соколи", null));
    }

    /// <summary>
    /// UX-35: a гуртковий who leaves stays гуртковий nowhere. The role ends with the membership and
    /// the journal says so; coming back later brings no role with it.
    /// </summary>
    [Fact]
    public async Task Leaving_EndsTheirRolesInThisKurin_AndRecordsEachOne()
    {
        var provid = new Leadership { LeadershipKey = Guid.NewGuid(), Type = LeadershipType.Group, GroupKey = _sokoly.GroupKey };
        _heldHere.Add(new Office { MemberKey = _membership.MemberKey, LeadershipKey = provid.LeadershipKey, Leadership = provid, Role = OfficeRole.Hurtkoviy, StartDate = new DateOnly(2025, 9, 1) });

        await Leave().Handle(new LeaveKurinCommand(_membership.MemberKey, _kurinKey), default);

        _leaderships.Verify(r => r.CloseForMemberInKurinAsync(_membership.MemberKey, _kurinKey, DateOnly.FromDateTime(_membership.LeftAtUtc!.Value), It.IsAny<CancellationToken>()), Times.Once);
        _heldHere.Should().OnlyContain(office => office.EndDate != null);
        var ended = _journal.Entries.Should().ContainSingle(entry => entry.Area == JournalArea.Office).Subject;
        ended.Action.Should().Be(JournalActionRules.Office.Ended);
        ended.KurinKey.Should().Be(_kurinKey);
        ended.SubjectKey.Should().Be(provid.LeadershipKey);
        ended.SubjectMemberKey.Should().Be(_membership.MemberKey);
        ended.Changes.Should().Equal(new JournalChangeDto("holder", "Олесь Юнак", null));
    }

    /// <summary>
    /// A впорядник who leaves runs no гурток of this kurin any more, so coming back brings neither the
    /// role nor its write access. What they run in another kurin is not this kurin's to end.
    /// </summary>
    [Fact]
    public async Task Leaving_RevokesTheGroupsTheyRunHere_AndOnlyHere()
    {
        var account = Guid.NewGuid();
        _membership.UserKey = account;
        var here = new MentorAssignmentEntity { MentorUserKey = account, GroupKey = _orly.GroupKey };
        var earlier = new MentorAssignmentEntity { MentorUserKey = account, GroupKey = _orly.GroupKey, RevokedAtUtc = DateTime.UtcNow.AddYears(-1) };
        var elsewhere = new MentorAssignmentEntity { MentorUserKey = account, GroupKey = Guid.NewGuid() };
        var revokedEarlier = earlier.RevokedAtUtc;
        _assignments.Setup(r => r.GetActiveGroupsAsync(account, _kurinKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new GroupRefDto(_orly.GroupKey, "Орли")]);
        _assignments.Setup(r => r.GetByMentorUserKeyAsync(account, It.IsAny<CancellationToken>()))
            .ReturnsAsync([here, earlier, elsewhere]);

        await Leave().Handle(new LeaveKurinCommand(_membership.MemberKey, _kurinKey), default);

        here.RevokedAtUtc.Should().Be(_membership.LeftAtUtc);
        earlier.RevokedAtUtc.Should().Be(revokedEarlier, "the earlier period stays in the history");
        elsewhere.RevokedAtUtc.Should().BeNull();
        var revoked = _journal.Entries.Should().ContainSingle(entry => entry.Action == JournalActionRules.Office.MentorRevoked).Subject;
        revoked.Area.Should().Be(JournalArea.Office);
        revoked.KurinKey.Should().Be(_kurinKey);
        revoked.SubjectKey.Should().Be(here.MentorAssignmentKey);
        revoked.SubjectMemberKey.Should().Be(_membership.MemberKey);
        revoked.Changes.Should().Equal(new JournalChangeDto("group", "Орли", null));
    }

    [Fact]
    public async Task Moving_IsRecordedFromGroupToGroup()
    {
        await Move().Handle(new MoveToGroupCommand(_membership.MemberKey, _kurinKey, _orly.GroupKey), default);

        var entry = _journal.Entries.Should().ContainSingle().Subject;
        entry.Action.Should().Be(JournalActionRules.Membership.MovedToGroup);
        entry.KurinKey.Should().Be(_kurinKey);
        entry.SubjectGroupKey.Should().Be(_sokoly.GroupKey);
        entry.Changes.Should().Equal(new JournalChangeDto("group", "Соколи", "Орли"));
    }

    [Fact]
    public async Task TakingSomeoneOutOfTheirGroup_IsRecordedAsAMoveToNone()
    {
        await Move().Handle(new MoveToGroupCommand(_membership.MemberKey, _kurinKey, null), default);

        _journal.Entries.Single().Changes.Should().Equal(new JournalChangeDto("group", "Соколи", null));
    }

    [Fact]
    public async Task MovingIntoTheGroupTheyAreIn_RecordsNothing()
    {
        await Move().Handle(new MoveToGroupCommand(_membership.MemberKey, _kurinKey, _sokoly.GroupKey), default);

        _journal.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task TakingThemselvesOut_IsRefused()
    {
        SignedInAsThem();

        var result = await Leave().Handle(new LeaveKurinCommand(_membership.MemberKey, _kurinKey), default);

        result.Type.Should().Be(ResultType.Forbidden);
        result.ErrorCode.Should().Be("OwnMembership");
        _membership.LeftAtUtc.Should().BeNull();
        _journal.Entries.Should().BeEmpty();
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task MovingThemselves_IsRefused()
    {
        SignedInAsThem();

        var result = await Move().Handle(new MoveToGroupCommand(_membership.MemberKey, _kurinKey, _orly.GroupKey), default);

        result.Type.Should().Be(ResultType.Forbidden);
        result.ErrorCode.Should().Be("OwnMembership");
        _membership.GroupKey.Should().Be(_sokoly.GroupKey);
        _journal.Entries.Should().BeEmpty();
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SomeoneElsesAccount_IsStillMoved()
    {
        _membership.UserKey = Guid.NewGuid();
        _currentUser.SetupGet(c => c.UserId).Returns(Guid.NewGuid());

        var result = await Move().Handle(new MoveToGroupCommand(_membership.MemberKey, _kurinKey, _orly.GroupKey), default);

        result.Type.Should().Be(ResultType.Success);
        _membership.GroupKey.Should().Be(_orly.GroupKey);
    }
}

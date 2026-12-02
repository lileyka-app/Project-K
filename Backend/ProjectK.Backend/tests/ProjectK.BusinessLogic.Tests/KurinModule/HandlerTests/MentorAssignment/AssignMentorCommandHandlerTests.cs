using ProjectK.BusinessLogic.Modules.KurinModule.Features.MentorAssignment;
using ProjectK.BusinessLogic.Shared.Models;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Dtos.JournalModule;
using ProjectK.Common.Entities.MemberModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Models.MemberModule;
using ProjectK.Common.Rules.JournalModule;
using MentorAssignmentEntity = ProjectK.Common.Entities.KurinModule.MentorAssignment;

namespace ProjectK.BusinessLogic.Tests.KurinModule.HandlerTests.MentorAssignment;

public class AssignMentorCommandHandlerTests
{
    private readonly Mock<IUnitOfWork> _uowMock = new();
    private readonly Mock<IMemberModule> _memberDirectory = new();
    private readonly Mock<IGroupRepository> _groupRepoMock = new();
    private readonly Mock<IMemberRepository> _memberRepoMock = new();
    private readonly Mock<IMentorAssignmentRepository> _mentorAssignmentRepoMock = new();
    private readonly Mock<IMembershipRepository> _membershipRepoMock = new();
    private readonly Mock<IBackendCacheService> _cacheMock = new();
    private readonly Mock<IIdentityModule> _accessChanges = new();
    private readonly JournalRecorder _journal = new(Mock.Of<ICurrentUserContext>());

    public AssignMentorCommandHandlerTests()
    {
        _uowMock.SetupGet(x => x.Groups).Returns(_groupRepoMock.Object);
        _uowMock.SetupGet(x => x.MentorAssignments).Returns(_mentorAssignmentRepoMock.Object);
        _uowMock.SetupGet(x => x.Memberships).Returns(_membershipRepoMock.Object);
        _uowMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
    }

    private static (Group group, Member member) BuildFixture(Guid groupKey, Guid kurinKey, Guid mentorUserKey)
    {
        var group = new Group("G", kurinKey) { GroupKey = groupKey, KurinKey = kurinKey };
        var member = new Member { MemberKey = Guid.NewGuid(), UserKey = mentorUserKey, FirstName = "A", LastName = "B", Email = "a@b.com", PhoneNumber = "1", DateOfBirth = new DateOnly(2000, 1, 1) };
        return (group, member);
    }

    private void BelongsTo(Guid kurinKey, Guid memberKey, Guid userKey)
    {
        _membershipRepoMock
            .Setup(r => r.GetActiveAsync(memberKey, kurinKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Membership { MemberKey = memberKey, UserKey = userKey, KurinKey = kurinKey });
    }

    [Fact]
    public async Task Handle_WhenTheirNewestMembershipIsInAnotherKurin_ShouldStillAssign()
    {
        var groupKey = Guid.NewGuid();
        var kurinKey = Guid.NewGuid();
        var mentorUserKey = Guid.NewGuid();
        var (group, member) = BuildFixture(groupKey, kurinKey, mentorUserKey);

        _groupRepoMock.Setup(x => x.GetByKeyAsync(groupKey, It.IsAny<CancellationToken>())).ReturnsAsync(group);
        _mentorAssignmentRepoMock.Setup(x => x.GetSpecificAssignmentAsync(mentorUserKey, groupKey, It.IsAny<CancellationToken>())).ReturnsAsync((MentorAssignmentEntity?)null);
        // The summary names the kurin they joined last, not the one this гурток is in.
        _memberDirectory
            .Setup(d => d.FindByAccountAsync(mentorUserKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MemberSummaryModel(member.MemberKey, mentorUserKey, "A", "B", "a@example.com", null));
        BelongsTo(kurinKey, member.MemberKey, mentorUserKey);
        var handler = new AssignMentorCommandHandler(_uowMock.Object, _memberDirectory.Object, _cacheMock.Object, _accessChanges.Object, _journal.Audit);

        var result = await handler.Handle(new AssignMentorCommand(mentorUserKey, groupKey), CancellationToken.None);

        result.Type.Should().Be(ResultType.Success);
        _mentorAssignmentRepoMock.Verify(x => x.Create(It.IsAny<MentorAssignmentEntity>(), It.IsAny<CancellationToken>()), Times.Once);
        _accessChanges.Verify(s => s.MarkUser(mentorUserKey), Times.Once);

        // Filed under the гурток's kurin, not the one the person joined last.
        var entry = _journal.Entries.Should().ContainSingle().Subject;
        entry.Area.Should().Be(JournalArea.Office);
        entry.Action.Should().Be(JournalActionRules.Office.MentorAssigned);
        entry.KurinKey.Should().Be(kurinKey);
        entry.SubjectKey.Should().Be(result.Data);
        entry.SubjectMemberKey.Should().Be(member.MemberKey);
        entry.SubjectLabel.Should().Be("Впорядник");
        entry.Changes.Should().Equal(new JournalChangeDto("group", null, "G"));
    }

    [Fact]
    public async Task Handle_ForAPlastunka_NamesHerVporiadnytsia()
    {
        var groupKey = Guid.NewGuid();
        var kurinKey = Guid.NewGuid();
        var mentorUserKey = Guid.NewGuid();
        var (group, member) = BuildFixture(groupKey, kurinKey, mentorUserKey);

        _groupRepoMock.Setup(x => x.GetByKeyAsync(groupKey, It.IsAny<CancellationToken>())).ReturnsAsync(group);
        _mentorAssignmentRepoMock.Setup(x => x.GetSpecificAssignmentAsync(mentorUserKey, groupKey, It.IsAny<CancellationToken>())).ReturnsAsync((MentorAssignmentEntity?)null);
        _memberDirectory
            .Setup(d => d.FindByAccountAsync(mentorUserKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MemberSummaryModel(member.MemberKey, mentorUserKey, "A", "B", "a@example.com", null, IsPlastunka: true));
        BelongsTo(kurinKey, member.MemberKey, mentorUserKey);
        var handler = new AssignMentorCommandHandler(_uowMock.Object, _memberDirectory.Object, _cacheMock.Object, _accessChanges.Object, _journal.Audit);

        await handler.Handle(new AssignMentorCommand(mentorUserKey, groupKey), CancellationToken.None);

        _journal.Entries.Should().ContainSingle().Subject.SubjectLabel.Should().Be("Впорядниця");
    }

    [Fact]
    public async Task Handle_WhenTheyHaveNoMembershipInTheGroupsKurin_ShouldRefuse()
    {
        var groupKey = Guid.NewGuid();
        var kurinKey = Guid.NewGuid();
        var mentorUserKey = Guid.NewGuid();
        var (group, member) = BuildFixture(groupKey, kurinKey, mentorUserKey);

        _groupRepoMock.Setup(x => x.GetByKeyAsync(groupKey, It.IsAny<CancellationToken>())).ReturnsAsync(group);
        _memberDirectory
            .Setup(d => d.FindByAccountAsync(mentorUserKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MemberSummaryModel(member.MemberKey, mentorUserKey, "A", "B", "a@example.com", null));
        var handler = new AssignMentorCommandHandler(_uowMock.Object, _memberDirectory.Object, _cacheMock.Object, _accessChanges.Object, _journal.Audit);

        var result = await handler.Handle(new AssignMentorCommand(mentorUserKey, groupKey), CancellationToken.None);

        result.Type.Should().Be(ResultType.Forbidden);
        _mentorAssignmentRepoMock.Verify(x => x.Create(It.IsAny<MentorAssignmentEntity>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenAssigned_ShouldCreateAssignmentAndSyncMemberRoles()
    {
        var groupKey = Guid.NewGuid();
        var kurinKey = Guid.NewGuid();
        var mentorUserKey = Guid.NewGuid();
        var (group, member) = BuildFixture(groupKey, kurinKey, mentorUserKey);

        _groupRepoMock.Setup(x => x.GetByKeyAsync(groupKey, It.IsAny<CancellationToken>())).ReturnsAsync(group);

        _mentorAssignmentRepoMock.Setup(x => x.GetSpecificAssignmentAsync(mentorUserKey, groupKey, It.IsAny<CancellationToken>())).ReturnsAsync((MentorAssignmentEntity?)null);
        _memberDirectory
            .Setup(d => d.FindByAccountAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MemberSummaryModel(member.MemberKey, mentorUserKey, "A", "B", "a@example.com", null));
        BelongsTo(kurinKey, member.MemberKey, mentorUserKey);
        var handler = new AssignMentorCommandHandler(_uowMock.Object, _memberDirectory.Object, _cacheMock.Object, _accessChanges.Object, _journal.Audit);
        var result = await handler.Handle(new AssignMentorCommand(mentorUserKey, groupKey), CancellationToken.None);

        result.Type.Should().Be(ResultType.Success);
        _mentorAssignmentRepoMock.Verify(x => x.Create(It.IsAny<MentorAssignmentEntity>(), It.IsAny<CancellationToken>()), Times.Once);
        // Access comes from the assignment itself, read when the next token is minted.
        _cacheMock.Verify(x => x.Invalidate(It.IsAny<CachePolicyModel>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenAlreadyActivelyAssigned_ShouldReturnConflictAndChangeNothing()
    {
        var groupKey = Guid.NewGuid();
        var kurinKey = Guid.NewGuid();
        var mentorUserKey = Guid.NewGuid();
        var (group, member) = BuildFixture(groupKey, kurinKey, mentorUserKey);

        _groupRepoMock.Setup(x => x.GetByKeyAsync(groupKey, It.IsAny<CancellationToken>())).ReturnsAsync(group);

        _mentorAssignmentRepoMock.Setup(x => x.GetSpecificAssignmentAsync(mentorUserKey, groupKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MentorAssignmentEntity { MentorAssignmentKey = Guid.NewGuid(), MentorUserKey = mentorUserKey, GroupKey = groupKey, AssignedAtUtc = DateTime.UtcNow });
        _memberDirectory
            .Setup(d => d.FindByAccountAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MemberSummaryModel(member.MemberKey, mentorUserKey, "A", "B", "a@example.com", null));
        BelongsTo(kurinKey, member.MemberKey, mentorUserKey);
        var handler = new AssignMentorCommandHandler(_uowMock.Object, _memberDirectory.Object, _cacheMock.Object, _accessChanges.Object, _journal.Audit);
        var result = await handler.Handle(new AssignMentorCommand(mentorUserKey, groupKey), CancellationToken.None);

        result.Type.Should().Be(ResultType.Conflict);
        _mentorAssignmentRepoMock.Verify(x => x.Create(It.IsAny<MentorAssignmentEntity>(), It.IsAny<CancellationToken>()), Times.Never);
        _cacheMock.Verify(x => x.Invalidate(It.IsAny<CachePolicyModel>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenPreviouslyRevoked_ShouldCreateNewAssignmentAndKeepTheOldOne()
    {
        var groupKey = Guid.NewGuid();
        var kurinKey = Guid.NewGuid();
        var mentorUserKey = Guid.NewGuid();
        var (group, member) = BuildFixture(groupKey, kurinKey, mentorUserKey);
        var revoked = new MentorAssignmentEntity
        {
            MentorAssignmentKey = Guid.NewGuid(),
            MentorUserKey = mentorUserKey,
            GroupKey = groupKey,
            AssignedAtUtc = DateTime.UtcNow.AddMonths(-3),
            RevokedAtUtc = DateTime.UtcNow.AddMonths(-1)
        };
        var revokedAt = revoked.RevokedAtUtc;

        _groupRepoMock.Setup(x => x.GetByKeyAsync(groupKey, It.IsAny<CancellationToken>())).ReturnsAsync(group);
        _mentorAssignmentRepoMock.Setup(x => x.GetSpecificAssignmentAsync(mentorUserKey, groupKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(revoked);
        _memberDirectory
            .Setup(d => d.FindByAccountAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MemberSummaryModel(member.MemberKey, mentorUserKey, "A", "B", "a@example.com", null));
        BelongsTo(kurinKey, member.MemberKey, mentorUserKey);
        var handler = new AssignMentorCommandHandler(_uowMock.Object, _memberDirectory.Object, _cacheMock.Object, _accessChanges.Object, _journal.Audit);

        var result = await handler.Handle(new AssignMentorCommand(mentorUserKey, groupKey), CancellationToken.None);

        result.Type.Should().Be(ResultType.Success);
        result.Data.Should().NotBe(revoked.MentorAssignmentKey);
        _mentorAssignmentRepoMock.Verify(x => x.Create(
            It.Is<MentorAssignmentEntity>(a => a.MentorUserKey == mentorUserKey && a.GroupKey == groupKey && a.RevokedAtUtc == null),
            It.IsAny<CancellationToken>()), Times.Once);
        revoked.RevokedAtUtc.Should().Be(revokedAt, "the earlier period stays in the history");
    }
}

using Moq;
using ProjectK.BusinessLogic.Modules.MemberModule.Services;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.Probe;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;
using ProjectK.BusinessLogic.Tests.TestHelpers;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.JournalModule;
using ProjectK.Common.Entities.ProbesAndBadgesModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Enums.ProbesAndBadgesModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.MemberModule;
using ProjectK.Common.Rules.JournalModule;

namespace ProjectK.BusinessLogic.Tests.ProbesAndBadgesModule.HandlerTests;

public class UpdateProbePointSignatureHandlerTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IMemberModule> _memberDirectoryMock;
    private readonly Mock<IMembershipDirectory> _memberships = new();
    private readonly Mock<IProbeProgressRepository> _probeProgressRepositoryMock;
    private readonly Mock<IProbePointProgressRepository> _probePointProgressRepositoryMock;
    private readonly Mock<ICurrentUserContext> _currentUserContextMock;
    private readonly UpdateProbePointSignatureCommandHandler _handler;
    private readonly Guid _kurinKey = Guid.NewGuid();
    private readonly JournalRecorder _journal;
    private readonly Mock<IMemberProbeSequenceService> _line = new();

    public UpdateProbePointSignatureHandlerTests()
    {
        _line.Setup(x => x.CanStartAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ProbeStart.Allowed);
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _memberDirectoryMock = new Mock<IMemberModule>();
        _probeProgressRepositoryMock = new Mock<IProbeProgressRepository>();
        _probePointProgressRepositoryMock = new Mock<IProbePointProgressRepository>();
        _currentUserContextMock = new Mock<ICurrentUserContext>();
        _unitOfWorkMock.SetupGet(x => x.ProbeProgresses).Returns(_probeProgressRepositoryMock.Object);
        _unitOfWorkMock.SetupGet(x => x.ProbePointProgresses).Returns(_probePointProgressRepositoryMock.Object);
        _unitOfWorkMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        _currentUserContextMock.SetupGet(x => x.UserId).Returns(Guid.NewGuid());
        _currentUserContextMock.Setup(x => x.IsInRole("Admin")).Returns(false);
        _currentUserContextMock.Setup(x => x.IsInRole("Manager")).Returns(false);
        _currentUserContextMock.Setup(x => x.IsInRole("Mentor")).Returns(true);
        _currentUserContextMock.Setup(x => x.IsInRole("User")).Returns(false);
        _currentUserContextMock.SetupGet(x => x.Roles).Returns(new[] { "Mentor" });

        _currentUserContextMock.SetupGet(x => x.KurinKey).Returns(_kurinKey);

        _journal = new JournalRecorder(
            _currentUserContextMock.Object,
            new CurrentMemberService(_currentUserContextMock.Object, _memberDirectoryMock.Object, Mock.Of<IMembershipDirectory>()));
        _journal.Serves(_unitOfWorkMock);

        _handler = new UpdateProbePointSignatureCommandHandler(
            _unitOfWorkMock.Object,
            _memberships.Object,
            _journal.Actors,
            _journal.Audit,
            Mock.Of<IProbeCatalogService>(),
            _line.Object);
    }

    [Fact]
    public async Task Signing_ShouldRefuseToStartAProbe_OutOfTurn()
    {
        var memberKey = Guid.NewGuid();
        _memberships
            .Setup(x => x.FindInYouthKurinAsync(memberKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(KurinPeople.In(memberKey, _kurinKey));
        _line.Setup(x => x.CanStartAsync(memberKey, "probe-2", It.IsAny<CancellationToken>()))
            .ReturnsAsync(ProbeStart.WaitsForPrevious);

        var result = await _handler.Handle(new UpdateProbePointSignatureCommand(memberKey, "probe-2", "p-1", true, null), CancellationToken.None);

        Assert.Equal(ResultType.Conflict, result.Type);
        Assert.Equal("ProbeWaitsForPrevious", result.ErrorCode);
        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Signing_ShouldNotAskTheTurn_OfAProbeUnderWay()
    {
        var memberKey = Guid.NewGuid();
        _memberships
            .Setup(x => x.FindInYouthKurinAsync(memberKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(KurinPeople.In(memberKey, _kurinKey));
        _probeProgressRepositoryMock
            .Setup(x => x.GetByMemberAndProbeIdAsync(memberKey, "probe-2", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProbeProgress { MemberKey = memberKey, KurinKey = _kurinKey, ProbeId = "probe-2", Status = ProbeProgressStatus.InProgress });

        await _handler.Handle(new UpdateProbePointSignatureCommand(memberKey, "probe-2", "p-1", true, null), CancellationToken.None);

        _line.Verify(x => x.CanStartAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Signing_ShouldRecordThePointInTheJournal_WithTheSubjectsGroup()
    {
        var memberKey = Guid.NewGuid();
        var groupKey = Guid.NewGuid();
        _journal.Knows(memberKey, _kurinKey, groupKey, "Олесь", "Юнак");
        _memberships
            .Setup(x => x.FindInYouthKurinAsync(memberKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(KurinPeople.In(memberKey, _kurinKey));
        _memberDirectoryMock
            .Setup(x => x.FindByAccountAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MemberSummaryModel(Guid.NewGuid(), _currentUserContextMock.Object.UserId, "Марта", "Впорядниця", "m@example.com", null));
        _probePointProgressRepositoryMock
            .Setup(x => x.GetByMemberAndProbeAsync(memberKey, "probe-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var result = await _handler.Handle(
            new UpdateProbePointSignatureCommand(memberKey, "probe-1", "point-1", true, "на сходинах"),
            CancellationToken.None);

        Assert.Equal(ResultType.Success, result.Type);
        var entry = Assert.Single(_journal.Entries);
        Assert.Equal(JournalActionRules.Probe.PointSigned, entry.Action);
        Assert.Equal(JournalArea.Probe, entry.Area);
        Assert.Equal(_kurinKey, entry.KurinKey);
        Assert.Equal("Марта Впорядниця", entry.ActorName);
        Assert.Equal("Mentor", entry.ActorRole);
        Assert.Equal(memberKey, entry.SubjectMemberKey);
        Assert.Equal("Олесь Юнак", entry.SubjectMemberName);
        Assert.Equal(groupKey, entry.SubjectGroupKey);
        Assert.Equal("probe-1", entry.SubjectLabel);
        Assert.Equal("на сходинах", entry.Note);
        var change = Assert.Single(entry.Changes);
        Assert.Equal(new JournalChangeDto("point", null, "point-1"), change);
    }

    [Fact]
    public async Task Handle_ShouldNotDowngradeClosedProbe_WhenUnsignDidNotChangePoint()
    {
        // Arrange
        var memberKey = Guid.NewGuid();
        var request = new UpdateProbePointSignatureCommand(memberKey, "probe-1", "point-1", false, null);

        _memberships
            .Setup(x => x.FindInYouthKurinAsync(memberKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(KurinPeople.In(memberKey, Guid.NewGuid()));

        _memberDirectoryMock
            .Setup(x => x.FindByAccountAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MemberSummaryModel?)null);

        _probePointProgressRepositoryMock
            .Setup(x => x.GetByMemberProbePointAsync(memberKey, "probe-1", "point-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync((ProbePointProgress?)null);

        var progress = new ProbeProgress
        {
            MemberKey = memberKey,
            KurinKey = Guid.NewGuid(),
            ProbeId = "probe-1",
            Status = ProbeProgressStatus.Completed,
            CompletedAtUtc = DateTime.UtcNow.AddHours(-1),
            CompletedByUserKey = Guid.NewGuid(),
            CompletedByName = "Mentor",
            CompletedByRole = "Mentor"
        };

        _probeProgressRepositoryMock
            .Setup(x => x.GetByMemberAndProbeIdAsync(memberKey, "probe-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(progress);

        _probePointProgressRepositoryMock
            .Setup(x => x.GetByMemberAndProbeAsync(memberKey, "probe-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        // Act
        var result = await _handler.Handle(request, CancellationToken.None);

        // Assert
        Assert.Equal(ResultType.Success, result.Type);
        Assert.Equal(ProbeProgressStatus.Completed, progress.Status);
        Assert.NotNull(progress.CompletedAtUtc);
        Assert.NotNull(progress.CompletedByUserKey);
        Assert.NotNull(progress.CompletedByName);
        Assert.NotNull(progress.CompletedByRole);
        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        Assert.Empty(_journal.Entries);
    }

    [Fact]
    public async Task Handle_ShouldDowngradeClosedProbe_WhenSignedPointIsUnSigned()
    {
        // Arrange
        var memberKey = Guid.NewGuid();
        var actorUserKey = _currentUserContextMock.Object.UserId!.Value;
        var request = new UpdateProbePointSignatureCommand(memberKey, "probe-1", "point-1", false, null);

        _memberships
            .Setup(x => x.FindInYouthKurinAsync(memberKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(KurinPeople.In(memberKey, Guid.NewGuid()));

        _memberDirectoryMock
            .Setup(x => x.FindByAccountAsync(actorUserKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync((MemberSummaryModel?)null);

        var pointProgress = new ProbePointProgress
        {
            MemberKey = memberKey,
            KurinKey = Guid.NewGuid(),
            ProbeId = "probe-1",
            PointId = "point-1",
            IsSigned = true,
            SignedAtUtc = DateTime.UtcNow,
            SignedByUserKey = actorUserKey,
            SignedByName = "Mentor",
            SignedByRole = "Mentor"
        };

        _probePointProgressRepositoryMock
            .Setup(x => x.GetByMemberProbePointAsync(memberKey, "probe-1", "point-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(pointProgress);

        var progress = new ProbeProgress
        {
            MemberKey = memberKey,
            KurinKey = Guid.NewGuid(),
            ProbeId = "probe-1",
            Status = ProbeProgressStatus.Completed,
            CompletedAtUtc = DateTime.UtcNow.AddHours(-1),
            CompletedByUserKey = actorUserKey,
            CompletedByName = "Mentor",
            CompletedByRole = "Mentor"
        };

        _probeProgressRepositoryMock
            .Setup(x => x.GetByMemberAndProbeIdAsync(memberKey, "probe-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(progress);

        _probePointProgressRepositoryMock
            .Setup(x => x.GetByMemberAndProbeAsync(memberKey, "probe-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync([pointProgress]);

        // Act
        var result = await _handler.Handle(request, CancellationToken.None);

        // Assert
        Assert.Equal(ResultType.Success, result.Type);
        Assert.False(pointProgress.IsSigned);
        Assert.Null(pointProgress.SignedAtUtc);
        Assert.Null(pointProgress.SignedByUserKey);
        Assert.Null(pointProgress.SignedByName);
        Assert.Null(pointProgress.SignedByRole);

        Assert.Equal(ProbeProgressStatus.InProgress, progress.Status);
        Assert.Null(progress.CompletedAtUtc);
        Assert.Null(progress.CompletedByUserKey);
        Assert.Null(progress.CompletedByName);
        Assert.Null(progress.CompletedByRole);

        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);

        // The unsign silently sent the проба back to work; the journal says so as its own entry.
        Assert.Collection(
            _journal.Entries,
            unsigned =>
            {
                Assert.Equal(JournalActionRules.Probe.PointUnsigned, unsigned.Action);
                Assert.Equal(new JournalChangeDto("point", "point-1", null), Assert.Single(unsigned.Changes));
                Assert.Equal(progress.ProbeProgressKey, unsigned.SubjectKey);
            },
            reopened =>
            {
                Assert.Equal(JournalActionRules.Probe.Reopened, reopened.Action);
                Assert.Equal(new JournalChangeDto("status", "Completed", "InProgress"), Assert.Single(reopened.Changes));
                Assert.Equal(progress.ProbeProgressKey, reopened.SubjectKey);
            });
    }
}

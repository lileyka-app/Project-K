using ProjectK.BusinessLogic.Modules.KurinModule.Features.Membership;
using ProjectK.BusinessLogic.Modules.KurinModule.Features.MembershipTransfer;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.BusinessLogic.Modules.MemberModule.Services;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Events.KurinModule;
using ProjectK.Common.Exceptions;
using ProjectK.Common.Models.MemberModule;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Tests.KurinModule.HandlerTests.MembershipHandlers;

/// <summary>
/// Nobody moves between kurins on their own, and no kurin takes someone from another without asking:
/// kurin B asks, the Звʼязковий of kurin A answers, and debt does not leave with the person.
/// </summary>
public class MembershipTransferTests
{
    private const string Code = "PL-4F7A2-9D4A1";
    private static readonly DateTimeOffset Now = new(2026, 10, 30, 12, 0, 0, TimeSpan.Zero);

    private readonly Guid _kurinA = Guid.NewGuid();
    private readonly Guid _kurinB = Guid.NewGuid();
    private readonly Guid _kurinC = Guid.NewGuid();
    private readonly Guid _person = Guid.NewGuid();
    private readonly Guid _account = Guid.NewGuid();

    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IMembershipRepository> _memberships = new();
    private readonly Mock<IMembershipTransferRepository> _requests = new();
    private readonly Mock<IKurinRepository> _kurins = new();
    private readonly Mock<IMentorAssignmentRepository> _assignments = new();
    private readonly Dictionary<Guid, Ulad> _branches = new();
    private readonly Mock<IMemberModule> _members = new();
    private readonly Mock<IDuesModule> _dues = new();
    private readonly Mock<IDomainEventPublisher> _events = new();
    private readonly Mock<ICurrentUserContext> _user = new();
    private readonly JournalRecorder _journal;
    private readonly FixedTimeProvider _time = new(Now);

    private readonly List<Membership> _standing = [];
    private readonly List<Membership> _opened = [];
    private readonly List<MembershipTransfer> _created = [];
    private readonly List<MembershipTransfer> _pending = [];
    private readonly List<MembershipTransfer> _asked = [];

    public MembershipTransferTests()
    {
        _journal = new JournalRecorder(_user.Object);
        _unitOfWork.SetupGet(u => u.Memberships).Returns(_memberships.Object);
        _unitOfWork.SetupGet(u => u.Leaderships).Returns(Mock.Of<ILeadershipRepository>(r =>
            r.CloseForMemberInKurinAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()) == Task.FromResult<IReadOnlyList<Office>>(Array.Empty<Office>())));
        _unitOfWork.SetupGet(u => u.MentorAssignments).Returns(_assignments.Object);
        _assignments.Setup(r => r.GetActiveGroupsAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _unitOfWork.SetupGet(u => u.MembershipTransfers).Returns(_requests.Object);
        _unitOfWork.SetupGet(u => u.Groups).Returns(Mock.Of<IGroupRepository>());
        _unitOfWork.SetupGet(u => u.Kurins).Returns(_kurins.Object);
        _kurins.Setup(r => r.GetByKeyAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid key, CancellationToken _) => new Kurin(1, _branches.GetValueOrDefault(key, Ulad.UPYu)) { KurinKey = key });
        _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        _memberships.Setup(r => r.GetActiveForMemberAsync(_person, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _standing.Where(m => m.LeftAtUtc is null).ToList());
        _memberships.Setup(r => r.GetActiveAsync(_person, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid _, Guid kurin, CancellationToken _) => _standing.FirstOrDefault(m => m.KurinKey == kurin && m.LeftAtUtc is null));
        _memberships.Setup(r => r.GetRecordsForMemberAsync(_person, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _standing.Select(m => new MembershipDto(m.MembershipKey, m.KurinKey, 1, _branches.GetValueOrDefault(m.KurinKey, Ulad.UPYu), null, m.GroupKey, null, m.Kind, m.JoinedAtUtc, m.LeftAtUtc)).ToList());
        _memberships.Setup(r => r.Open(It.IsAny<Membership>())).Callback<Membership>(m => { _opened.Add(m); _standing.Add(m); });

        _requests.Setup(r => r.Create(It.IsAny<MembershipTransfer>(), It.IsAny<CancellationToken>()))
            .Callback<MembershipTransfer, CancellationToken>((r, _) => _created.Add(r));
        _requests.Setup(r => r.GetPendingAsync(_person, _kurinB, It.IsAny<CancellationToken>())).ReturnsAsync(() => _pending);
        _requests.Setup(r => r.GetPendingFromAsync(_person, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid _, Guid from, CancellationToken _) => _asked.Where(r => r.FromKurinKey == from && r.Status == MembershipTransferStatus.Pending).ToList());

        var summary = new MemberSummaryModel(_person, _account, "Назар", "Коваль", "n@x", null);
        _members.Setup(d => d.FindAsync(_person, It.IsAny<CancellationToken>())).ReturnsAsync(summary);
        _members.Setup(d => d.GetLevelsAsync(_person, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _members.Setup(d => d.GetWaitingLevelsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _members.Setup(d => d.FindByPublicIdAsync(Code, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MemberCardModel(_person, Code, "Назар", "Коваль", null));
    }

    private void ActingIn(Guid kurinKey) => _user.SetupGet(u => u.KurinKey).Returns(kurinKey);

    private Membership StandsIn(Guid kurinKey)
    {
        var membership = new Membership { MemberKey = _person, UserKey = _account, KurinKey = kurinKey, JoinedAtUtc = Now.UtcDateTime.AddYears(-2) };
        _standing.Add(membership);
        return membership;
    }

    private MembershipMoveService Moves() => new(_unitOfWork.Object, _journal.Audit, _events.Object, _dues.Object, _time, _members.Object, Mock.Of<IBackendCacheService>());

    private CreateMembershipTransferCommandHandler Create() =>
        new(_unitOfWork.Object, _members.Object, Moves(), _events.Object, _user.Object, Mock.Of<IIdentityModule>(), _time);

    private DecideMembershipTransferCommandHandler Decide() =>
        new(_unitOfWork.Object, _members.Object, Moves(), _events.Object, _user.Object, Mock.Of<IIdentityModule>(), _time);

    private MembershipTransfer Asked(MembershipTransferKind kind, DateTime? expires = null, Guid? by = null)
    {
        var request = new MembershipTransfer
        {
            Kind = kind,
            MemberKey = _person,
            FromKurinKey = _kurinA,
            ToKurinKey = by ?? _kurinB,
            CreatedAtUtc = Now.UtcDateTime.AddDays(-1),
            ExpiresAtUtc = expires ?? Now.UtcDateTime.AddDays(13)
        };
        _requests.Setup(r => r.GetAsync(request.MembershipTransferKey, It.IsAny<CancellationToken>())).ReturnsAsync(request);
        _asked.Add(request);
        return request;
    }

    private void Owes(decimal amount) =>
        _dues.Setup(d => d.GetOwedAsync(_kurinA, It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync(amount);

    // ── Asking ──────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task AskingForSomeoneInAnotherKurin_SendsTheRequestThere_AndOpensNothing()
    {
        ActingIn(_kurinB);
        StandsIn(_kurinA);

        var result = await Create().Handle(new CreateMembershipTransferCommand(_kurinB, Code, null, MembershipTransferKind.Move, MembershipKind.Youth), default);

        result.Type.Should().Be(ResultType.Created);
        result.Data!.Joined.Should().BeFalse();
        var request = _created.Should().ContainSingle().Subject;
        request.FromKurinKey.Should().Be(_kurinA);
        request.ToKurinKey.Should().Be(_kurinB);
        request.ExpiresAtUtc.Should().Be(Now.UtcDateTime.AddDays(14));
        _opened.Should().BeEmpty();
        _events.Verify(e => e.PublishAsync(It.Is<MembershipTransferOpened>(r => r.FromKurinKey == _kurinA), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SomeoneWhoStandsNowhere_IsTakenInAtOnce()
    {
        ActingIn(_kurinB);

        var result = await Create().Handle(new CreateMembershipTransferCommand(_kurinB, Code, null, MembershipTransferKind.Move, MembershipKind.Youth), default);

        result.Data!.Joined.Should().BeTrue();
        _opened.Should().ContainSingle(m => m.KurinKey == _kurinB && m.UserKey == _account);
        _created.Should().BeEmpty();
    }

    [Fact]
    public async Task SomeoneInSeveralKurins_NeedsTheKurinToAsk()
    {
        ActingIn(_kurinB);
        StandsIn(_kurinA);
        StandsIn(Guid.NewGuid());

        var result = await Create().Handle(new CreateMembershipTransferCommand(_kurinB, Code, null, MembershipTransferKind.AlsoJoin, MembershipKind.Staff), default);

        result.ErrorCode.Should().Be("ChooseKurin");
        _created.Should().BeEmpty();
    }

    [Fact]
    public async Task AskingTwice_IsRefusedWhileTheFirstWaits()
    {
        ActingIn(_kurinB);
        StandsIn(_kurinA);
        _pending.Add(Asked(MembershipTransferKind.Move));

        var result = await Create().Handle(new CreateMembershipTransferCommand(_kurinB, Code, null, MembershipTransferKind.Move, MembershipKind.Youth), default);

        result.ErrorCode.Should().Be("RequestPending");
    }

    [Fact]
    public async Task AKeyOfSomeoneWhoNeverStoodHere_IsUnknown()
    {
        ActingIn(_kurinB);
        StandsIn(_kurinA);

        var result = await Create().Handle(new CreateMembershipTransferCommand(_kurinB, null, _person, MembershipTransferKind.Move, MembershipKind.Youth), default);

        result.Type.Should().Be(ResultType.NotFound);
    }

    [Fact]
    public async Task AskingFromAnotherKurinsScope_IsForbidden()
    {
        ActingIn(_kurinA);

        var result = await Create().Handle(new CreateMembershipTransferCommand(_kurinB, Code, null, MembershipTransferKind.Move, MembershipKind.Youth), default);

        result.Type.Should().Be(ResultType.Forbidden);
    }

    // ── Answering ───────────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task ApprovingATransfer_ClosesKurinA_AndOpensKurinB()
    {
        ActingIn(_kurinA);
        var inA = StandsIn(_kurinA);
        Owes(0);
        var request = Asked(MembershipTransferKind.Move);

        var result = await Decide().Handle(new DecideMembershipTransferCommand(_kurinA, request.MembershipTransferKey, Approve: true), default);

        result.Type.Should().Be(ResultType.Success);
        inA.LeftAtUtc.Should().NotBeNull();
        _opened.Should().ContainSingle(m => m.KurinKey == _kurinB);
        request.Status.Should().Be(MembershipTransferStatus.Approved);
        _events.Verify(e => e.PublishAsync(It.Is<MembershipLeft>(l => l.KurinKey == _kurinA), It.IsAny<CancellationToken>()), Times.Once);
        _events.Verify(e => e.PublishAsync(It.Is<MembershipTransferDecided>(d => d.Approved), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ATransfer_WaitsWhileThePersonOwesKurinA()
    {
        ActingIn(_kurinA);
        var inA = StandsIn(_kurinA);
        Owes(460);
        var request = Asked(MembershipTransferKind.Move);

        var result = await Decide().Handle(new DecideMembershipTransferCommand(_kurinA, request.MembershipTransferKey, Approve: true), default);

        result.ErrorCode.Should().Be("MemberOwesDues");
        inA.LeftAtUtc.Should().BeNull();
        _opened.Should().BeEmpty();
        request.Status.Should().Be(MembershipTransferStatus.Pending);
    }

    [Fact]
    public async Task AlsoJoin_KeepsKurinA_AndIgnoresDebt()
    {
        ActingIn(_kurinA);
        var inA = StandsIn(_kurinA);
        Owes(460);
        var request = Asked(MembershipTransferKind.AlsoJoin);

        await Decide().Handle(new DecideMembershipTransferCommand(_kurinA, request.MembershipTransferKey, Approve: true), default);

        inA.LeftAtUtc.Should().BeNull();
        _opened.Should().ContainSingle(m => m.KurinKey == _kurinB);
    }

    [Fact]
    public async Task Declining_ChangesNoMembership()
    {
        ActingIn(_kurinA);
        var inA = StandsIn(_kurinA);
        var request = Asked(MembershipTransferKind.Move);

        await Decide().Handle(new DecideMembershipTransferCommand(_kurinA, request.MembershipTransferKey, Approve: false), default);

        request.Status.Should().Be(MembershipTransferStatus.Declined);
        inA.LeftAtUtc.Should().BeNull();
        _opened.Should().BeEmpty();
    }

    [Fact]
    public async Task ALapsedRequest_CannotBeApproved()
    {
        ActingIn(_kurinA);
        StandsIn(_kurinA);
        var request = Asked(MembershipTransferKind.Move, expires: Now.UtcDateTime.AddMinutes(-1));

        var result = await Decide().Handle(new DecideMembershipTransferCommand(_kurinA, request.MembershipTransferKey, Approve: true), default);

        result.ErrorCode.Should().Be("RequestClosed");
        _opened.Should().BeEmpty();
    }

    [Fact]
    public async Task TwoKurinsAskingForOnePerson_OnlyTheFirstApprovedGetsThem()
    {
        ActingIn(_kurinA);
        StandsIn(_kurinA);
        Owes(0);
        var toB = Asked(MembershipTransferKind.Move);
        var toC = Asked(MembershipTransferKind.Move, by: _kurinC);

        await Decide().Handle(new DecideMembershipTransferCommand(_kurinA, toB.MembershipTransferKey, Approve: true), default);

        toC.IsOpen(Now.UtcDateTime).Should().BeFalse();
        toC.Status.Should().Be(MembershipTransferStatus.Pending);
        toB.Status.Should().Be(MembershipTransferStatus.Approved);
        toB.ExpiresAtUtc.Should().Be(Now.UtcDateTime.AddDays(13));

        var second = await Decide().Handle(new DecideMembershipTransferCommand(_kurinA, toC.MembershipTransferKey, Approve: true), default);

        second.ErrorCode.Should().Be("RequestClosed");
        _opened.Should().ContainSingle().Which.KurinKey.Should().Be(_kurinB);
    }

    [Fact]
    public async Task ARequestAboutSomeoneWhoHasLeft_CannotBeApproved_AndLapses()
    {
        ActingIn(_kurinA);
        StandsIn(_kurinA).LeftAtUtc = Now.UtcDateTime.AddDays(-1);
        var request = Asked(MembershipTransferKind.AlsoJoin);

        var result = await Decide().Handle(new DecideMembershipTransferCommand(_kurinA, request.MembershipTransferKey, Approve: true), default);

        result.ErrorCode.Should().Be("MemberNotHere");
        request.IsOpen(Now.UtcDateTime).Should().BeFalse();
        _opened.Should().BeEmpty();
    }

    [Fact]
    public async Task TwoAnswersAtOnce_TheSecondSaveIsRefused()
    {
        ActingIn(_kurinA);
        StandsIn(_kurinA);
        var request = Asked(MembershipTransferKind.Move);
        _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new StaleRowException(new Exception()));

        var result = await Decide().Handle(new DecideMembershipTransferCommand(_kurinA, request.MembershipTransferKey, Approve: false), default);

        result.Type.Should().Be(ResultType.Conflict);
        result.ErrorCode.Should().Be("RequestClosed");
    }

    [Fact]
    public async Task TheMenusDot_CountsWaitingRequests_WithoutReadingDebt()
    {
        ActingIn(_kurinA);
        _requests.Setup(r => r.CountOpenToAnswerAsync(_kurinA, Now.UtcDateTime, It.IsAny<CancellationToken>())).ReturnsAsync(2);

        var result = await new CountWaitingMembershipTransfersQueryHandler(_unitOfWork.Object, _user.Object, _time)
            .Handle(new CountWaitingMembershipTransfersQuery(_kurinA), default);

        result.Data.Should().Be(2);
        _dues.Verify(d => d.GetOwedAsync(It.IsAny<Guid>(), It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task TheMenusDot_OfAnotherKurin_IsForbidden()
    {
        ActingIn(_kurinB);

        var result = await new CountWaitingMembershipTransfersQueryHandler(_unitOfWork.Object, _user.Object, _time)
            .Handle(new CountWaitingMembershipTransfersQuery(_kurinA), default);

        result.Type.Should().Be(ResultType.Forbidden);
    }

    [Fact]
    public async Task OnlyTheAskedKurin_Answers()
    {
        ActingIn(_kurinB);
        var request = Asked(MembershipTransferKind.Move);

        var result = await Decide().Handle(new DecideMembershipTransferCommand(_kurinB, request.MembershipTransferKey, Approve: true), default);

        result.Type.Should().Be(ResultType.NotFound);
    }

    // ── Withdrawing ─────────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task TheAskingKurin_WithdrawsItsRequest_AndOnlyIt()
    {
        var request = Asked(MembershipTransferKind.Move);
        var cancel = new CancelMembershipTransferCommandHandler(_unitOfWork.Object, _user.Object, _time);

        ActingIn(_kurinA);
        (await cancel.Handle(new CancelMembershipTransferCommand(_kurinA, request.MembershipTransferKey), default)).Type.Should().Be(ResultType.NotFound);

        ActingIn(_kurinB);
        (await cancel.Handle(new CancelMembershipTransferCommand(_kurinB, request.MembershipTransferKey), default)).Type.Should().Be(ResultType.Success);
        request.Status.Should().Be(MembershipTransferStatus.Cancelled);
    }

    // ── Taking straight ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task TakingByHand_SomeoneWhoStandsElsewhere_SendsYouToARequest()
    {
        StandsIn(_kurinA);
        _unitOfWork.SetupGet(u => u.Kurins).Returns(Mock.Of<IKurinRepository>(r =>
            r.GetByKeyAsync(_kurinB, It.IsAny<CancellationToken>()) == Task.FromResult<Kurin?>(new Kurin(15))));
        var join = new JoinKurinCommandHandler(_unitOfWork.Object, _members.Object, Mock.Of<IIdentityModule>(), _journal.Audit);

        var result = await join.Handle(
            new JoinKurinCommand(Guid.Empty, _kurinB, null, MembershipKind.Youth, Code, OnlyIfStandingNowhere: true), default);

        result.ErrorCode.Should().Be("StandsInAnotherKurin");
        _opened.Should().BeEmpty();
    }

    // ── Former members ──────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task FormerMembers_ComeWithTheKurinsTheyStandInNow()
    {
        ActingIn(_kurinB);
        StandsIn(_kurinA);
        var nowhere = Guid.NewGuid();
        _memberships.Setup(r => r.GetFormerInKurinAsync(_kurinB, It.IsAny<CancellationToken>())).ReturnsAsync(
        [
            new FormerMemberDto(_person, "Назар", null, "Коваль", null, null, Now.UtcDateTime.AddYears(-3), Now.UtcDateTime.AddYears(-1)),
            new FormerMemberDto(nowhere, "Віталій", null, "Бойко", null, null, Now.UtcDateTime.AddYears(-3), Now.UtcDateTime.AddMonths(-2))
        ]);
        _memberships.Setup(r => r.GetActiveForMemberAsync(nowhere, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _memberships.Setup(r => r.GetRecordsForMemberAsync(nowhere, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _unitOfWork.SetupGet(u => u.Kurins).Returns(Mock.Of<IKurinRepository>(r =>
            r.GetByKeyAsync(_kurinA, It.IsAny<CancellationToken>()) == Task.FromResult<Kurin?>(new Kurin(1))));

        var result = await new GetFormerStandingQueryHandler(_unitOfWork.Object, _user.Object, Moves()).Handle(new GetFormerStandingQuery(_kurinB), default);

        result.Data!.Should().HaveCount(2);
        result.Data[0].StandsIn.Should().ContainSingle().Which.Number.Should().Be(1);
        result.Data[1].StandsIn.Should().BeEmpty();
    }

    [Fact]
    public async Task FormerMembers_OfAnotherKurin_AreForbidden()
    {
        ActingIn(_kurinA);

        var result = await new GetFormerStandingQueryHandler(_unitOfWork.Object, _user.Object, Moves()).Handle(new GetFormerStandingQuery(_kurinB), default);

        result.Type.Should().Be(ResultType.Forbidden);
    }

    // ── Youth and senior lines ──────────────────────────────────────────────────────────────────

    private void Senior(Guid kurinKey) => _branches[kurinKey] = Ulad.USP;

    private void HoldsASeniorLevel() =>
        _members.Setup(d => d.GetLevelsAsync(_person, It.IsAny<CancellationToken>())).ReturnsAsync([PlastLevel.Uchasnyk, PlastLevel.Starshoplastun]);

    private Task<ProjectK.Common.Models.Shared.ServiceResult<ProjectK.Common.Dtos.KurinModule.MembershipTransferSentDto>> AskFromB(
        MembershipTransferKind kind, MembershipKind as_ = MembershipKind.Youth, Guid? from = null) =>
        Create().Handle(new CreateMembershipTransferCommand(_kurinB, Code, null, kind, as_, from), default);

    [Fact]
    public async Task ASeniorKurin_DoesNotAskForSomeoneStillInUpyu()
    {
        Senior(_kurinB);
        ActingIn(_kurinB);
        StandsIn(_kurinA);

        (await AskFromB(MembershipTransferKind.AlsoJoin)).ErrorCode.Should().Be("PersonStillYouth");
        (await AskFromB(MembershipTransferKind.Move)).ErrorCode.Should().Be("PersonStillYouth");
        _created.Should().BeEmpty();
        _opened.Should().BeEmpty();
    }

    [Fact]
    public async Task ASeniorKurin_DoesNotAskForSomeoneInNoKurinWithoutASeniorLevel()
    {
        Senior(_kurinB);
        ActingIn(_kurinB);

        (await AskFromB(MembershipTransferKind.AlsoJoin)).ErrorCode.Should().Be("PersonStillYouth");
        _created.Should().BeEmpty();
    }

    [Fact]
    public async Task ASeniorKurin_AsksSomeoneInNoKurin_ByTheSeniorLevelTheyEnteredThemself()
    {
        Senior(_kurinB);
        ActingIn(_kurinB);
        _members.Setup(d => d.GetWaitingLevelsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new WaitingLevelModel(_person, Guid.NewGuid(), PlastLevel.Starshoplastun, new DateOnly(2025, 5, 1))]);

        var result = await AskFromB(MembershipTransferKind.AlsoJoin);

        result.Data!.PersonAnswers.Should().BeTrue("nobody else could confirm the ступінь for them");
    }

    [Fact]
    public async Task ApprovingASeniorKurinsRequest_IsRefused_WhileThePersonIsStillInUpyu()
    {
        Senior(_kurinB);
        ActingIn(_kurinA);
        StandsIn(_kurinA);
        var request = Asked(MembershipTransferKind.AlsoJoin);

        var result = await Decide().Handle(new DecideMembershipTransferCommand(_kurinA, request.MembershipTransferKey, Approve: true), default);

        result.ErrorCode.Should().Be("PersonStillYouth");
        request.IsOpen(Now.UtcDateTime).Should().BeFalse();
        _opened.Should().BeEmpty();
    }

    [Fact]
    public async Task TheAskingScreen_HearsThatThePersonIsStillInUpyu()
    {
        Senior(_kurinB);
        StandsIn(_kurinA);

        (await Moves().TransferOptionsAsync(_person, _kurinB, default)).StillYouth.Should().BeTrue();

        HoldsASeniorLevel();
        (await Moves().TransferOptionsAsync(_person, _kurinB, default)).StillYouth.Should().BeFalse();
    }

    [Fact]
    public async Task ASeniorKurin_AsksTheYouthKurinOfAJunak_OnlyToTakeThemInAlongside()
    {
        Senior(_kurinB);
        ActingIn(_kurinB);
        StandsIn(_kurinA);
        HoldsASeniorLevel();

        var transfer = await AskFromB(MembershipTransferKind.Move);
        transfer.ErrorCode.Should().Be("TransferAcrossLines");

        var alongside = await AskFromB(MembershipTransferKind.AlsoJoin);
        alongside.Type.Should().Be(ResultType.Created);
        _created.Should().ContainSingle().Which.FromKurinKey.Should().Be(_kurinA, "a юнак never answers for themselves");
    }

    [Fact]
    public async Task ASeniorKurin_AsksAStaffMemberOfAYouthKurin_Themself()
    {
        Senior(_kurinB);
        HoldsASeniorLevel();
        ActingIn(_kurinB);
        StandsIn(_kurinA).Kind = MembershipKind.Staff;

        var result = await AskFromB(MembershipTransferKind.AlsoJoin);

        result.Data!.PersonAnswers.Should().BeTrue();
        _created.Should().ContainSingle().Which.FromKurinKey.Should().BeNull();
        _events.Verify(e => e.PublishAsync(
            It.Is<MembershipTransferOpened>(r => r.FromKurinKey == null && r.MemberUserKey == _account), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ASeniorKurin_AsksSomeoneWhoLeftEveryKurin_Themself()
    {
        Senior(_kurinB);
        HoldsASeniorLevel();
        ActingIn(_kurinB);

        var result = await AskFromB(MembershipTransferKind.AlsoJoin);

        result.Data!.Joined.Should().BeFalse();
        result.Data.PersonAnswers.Should().BeTrue();
        _opened.Should().BeEmpty();
    }

    [Fact]
    public async Task ASeniorKurin_AsksTheOtherSeniorKurin_EvenWhenThePersonIsStillAJunakSomewhere()
    {
        Senior(_kurinB);
        HoldsASeniorLevel();
        Senior(_kurinC);
        ActingIn(_kurinB);
        StandsIn(_kurinA);
        StandsIn(_kurinC);

        var result = await AskFromB(MembershipTransferKind.Move);

        result.Type.Should().Be(ResultType.Created);
        _created.Should().ContainSingle().Which.FromKurinKey.Should().Be(_kurinC);
    }

    [Fact]
    public async Task ASeniorKurin_TakesNobodyInAsStaff()
    {
        Senior(_kurinB);
        HoldsASeniorLevel();
        ActingIn(_kurinB);
        StandsIn(_kurinA);

        var result = await AskFromB(MembershipTransferKind.AlsoJoin, MembershipKind.Staff);

        result.ErrorCode.Should().Be("SeniorKurinTakesMembers");
        _created.Should().BeEmpty();
    }

    [Fact]
    public async Task AYouthKurin_AsksSomeoneOnlyInASeniorKurin_Themself_AndNeverTakesThemFromThere()
    {
        Senior(_kurinA);
        ActingIn(_kurinB);
        StandsIn(_kurinA);

        (await AskFromB(MembershipTransferKind.Move)).ErrorCode.Should().Be("TransferAcrossLines");
        var result = await AskFromB(MembershipTransferKind.AlsoJoin, MembershipKind.Staff);

        result.Data!.PersonAnswers.Should().BeTrue();
    }

    [Fact]
    public async Task ASeniorKurin_TakesSomeoneFromAnotherSeniorKurin_OnlyByTransfer()
    {
        Senior(_kurinA);
        Senior(_kurinB);
        HoldsASeniorLevel();
        ActingIn(_kurinB);
        StandsIn(_kurinA);

        var offer = await Moves().TransferOptionsAsync(_person, _kurinB, default);
        offer.TransferAllowed.Should().BeTrue();
        offer.AlongsideAllowed.Should().BeFalse();

        (await AskFromB(MembershipTransferKind.AlsoJoin)).ErrorCode.Should().Be("SecondSeniorKurin");
        (await AskFromB(MembershipTransferKind.Move)).Type.Should().Be(ResultType.Created);
        _created.Should().ContainSingle().Which.Kind.Should().Be(MembershipTransferKind.Move);
    }

    [Fact]
    public async Task ASeniorMember_MayStillBeAskedAlongside_ByAYouthKurin()
    {
        Senior(_kurinA);
        StandsIn(_kurinA);

        (await Moves().TransferOptionsAsync(_person, _kurinB, default)).AlongsideAllowed.Should().BeTrue();
    }

    [Fact]
    public async Task ApprovingAlsoJoin_IntoASecondSeniorKurin_IsRefused_AndLapses()
    {
        Senior(_kurinA);
        Senior(_kurinB);
        HoldsASeniorLevel();
        ActingIn(_kurinA);
        var inA = StandsIn(_kurinA);
        var request = Asked(MembershipTransferKind.AlsoJoin);

        var result = await Decide().Handle(new DecideMembershipTransferCommand(_kurinA, request.MembershipTransferKey, Approve: true), default);

        result.ErrorCode.Should().Be("SecondSeniorKurin");
        request.IsOpen(Now.UtcDateTime).Should().BeFalse();
        inA.LeftAtUtc.Should().BeNull();
        _opened.Should().BeEmpty();
    }

    [Fact]
    public async Task ApprovingATransfer_BetweenSeniorKurins_MovesThePerson()
    {
        Senior(_kurinA);
        Senior(_kurinB);
        HoldsASeniorLevel();
        ActingIn(_kurinA);
        var inA = StandsIn(_kurinA);
        var request = Asked(MembershipTransferKind.Move);

        var result = await Decide().Handle(new DecideMembershipTransferCommand(_kurinA, request.MembershipTransferKey, Approve: true), default);

        result.Type.Should().Be(ResultType.Success);
        inA.LeftAtUtc.Should().NotBeNull();
        _opened.Should().ContainSingle(m => m.KurinKey == _kurinB);
    }

    // ── The person's own answer ─────────────────────────────────────────────────────────────────

    private MembershipTransfer Invitation()
    {
        var request = Asked(MembershipTransferKind.AlsoJoin);
        request.FromKurinKey = null;
        _user.SetupGet(u => u.UserId).Returns(_account);
        _members.Setup(d => d.FindByAccountAsync(_account, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MemberSummaryModel(_person, _account, "Назар", "Коваль", "n@x", null));
        return request;
    }

    private AnswerMyMembershipTransferCommandHandler Answer() =>
        new(_unitOfWork.Object, new CurrentMemberService(_user.Object, _members.Object, Mock.Of<IKurinModule>()), Moves(), _events.Object, _user.Object, Mock.Of<IIdentityModule>(), _time);

    [Fact]
    public async Task AcceptingAnInvitation_AddsAMembership_AndClosesNothing()
    {
        var kept = StandsIn(_kurinA);
        var invitation = Invitation();

        var result = await Answer().Handle(new AnswerMyMembershipTransferCommand(invitation.MembershipTransferKey, Accept: true), default);

        result.Type.Should().Be(ResultType.Success);
        invitation.Status.Should().Be(MembershipTransferStatus.Approved);
        _opened.Should().ContainSingle().Which.KurinKey.Should().Be(_kurinB);
        kept.LeftAtUtc.Should().BeNull();
    }

    [Fact]
    public async Task AcceptingAnInvitation_IntoASecondSeniorKurin_IsRefused()
    {
        Senior(_kurinB);
        Senior(_kurinC);
        HoldsASeniorLevel();
        StandsIn(_kurinC);
        var invitation = Invitation();

        var result = await Answer().Handle(new AnswerMyMembershipTransferCommand(invitation.MembershipTransferKey, Accept: true), default);

        result.ErrorCode.Should().Be("SecondSeniorKurin");
        invitation.IsOpen(Now.UtcDateTime).Should().BeFalse();
        _opened.Should().BeEmpty();
    }

    [Fact]
    public async Task DecliningAnInvitation_OpensNothing()
    {
        var invitation = Invitation();

        await Answer().Handle(new AnswerMyMembershipTransferCommand(invitation.MembershipTransferKey, Accept: false), default);

        invitation.Status.Should().Be(MembershipTransferStatus.Declined);
        _opened.Should().BeEmpty();
    }

    [Fact]
    public async Task ARequestAKurinAnswers_IsNotThePersonsToAnswer()
    {
        var request = Invitation();
        request.FromKurinKey = _kurinA;

        var result = await Answer().Handle(new AnswerMyMembershipTransferCommand(request.MembershipTransferKey, Accept: true), default);

        result.Type.Should().Be(ResultType.NotFound);
        _opened.Should().BeEmpty();
    }
}

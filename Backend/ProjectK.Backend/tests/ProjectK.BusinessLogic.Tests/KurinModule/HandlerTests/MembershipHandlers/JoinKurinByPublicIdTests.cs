using FluentAssertions;
using Moq;
using ProjectK.BusinessLogic.Modules.KurinModule.Features.Membership;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.BusinessLogic.Tests.TestHelpers;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.JournalModule;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.MemberModule;
using ProjectK.Common.Rules.JournalModule;

namespace ProjectK.BusinessLogic.Tests.KurinModule.HandlerTests.MembershipHandlers;

/// <summary>
/// Taking someone into a second kurin. The провід has a code the person gave them, not a key from
/// this kurin's database — everything here is about that being enough, and about it saying no more
/// than it has to.
/// </summary>
public class JoinKurinByPublicIdTests
{
    private const string Code = "PL-4F7K2-9M4A1";

    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IMemberModule> _members = new();
    private readonly Mock<IMembershipRepository> _memberships = new();
    private readonly Mock<IKurinRepository> _kurins = new();
    private readonly Mock<IGroupRepository> _groups = new();
    private readonly Mock<IIdentityModule> _accessChanges = new();
    private readonly JournalRecorder _journal = new(Mock.Of<ICurrentUserContext>());

    private readonly Guid _memberKey = Guid.NewGuid();
    private readonly Guid _kurinKey = Guid.NewGuid();

    private readonly JoinKurinCommandHandler _join;
    private readonly FindMemberByPublicIdQueryHandler _lookup;

    public JoinKurinByPublicIdTests()
    {
        _unitOfWork.SetupGet(u => u.Memberships).Returns(_memberships.Object);
        _unitOfWork.SetupGet(u => u.Kurins).Returns(_kurins.Object);
        _unitOfWork.SetupGet(u => u.Groups).Returns(_groups.Object);
        _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        _kurins
            .Setup(r => r.GetByKeyAsync(_kurinKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Kurin(42) { KurinKey = _kurinKey });

        _members
            .Setup(d => d.FindByPublicIdAsync(Code, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MemberCardModel(_memberKey, Code, "Оксана", "Тестова", null));
        _members
            .Setup(d => d.FindAsync(_memberKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MemberSummaryModel(
                _memberKey, Guid.NewGuid(), "Оксана", "Тестова", "o@example.com", null));

        _memberships.Setup(r => r.GetRecordsForMemberAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _join = new JoinKurinCommandHandler(_unitOfWork.Object, _members.Object, _accessChanges.Object, _journal.Audit);
        _lookup = new FindMemberByPublicIdQueryHandler(_members.Object, _unitOfWork.Object, new MembershipMoveService(_unitOfWork.Object, Mock.Of<IJournalModule>(), Mock.Of<IDomainEventPublisher>(), Mock.Of<IDuesModule>(), TimeProvider.System, _members.Object));
    }

    [Fact]
    public async Task ACode_ShouldBeEnoughToTakeSomeoneIn()
    {
        Membership? opened = null;
        _memberships.Setup(r => r.Open(It.IsAny<Membership>()))
            .Callback<Membership>(membership => opened = membership);

        var result = await _join.Handle(
            new JoinKurinCommand(Guid.Empty, _kurinKey, null, MembershipKind.Youth, Code),
            CancellationToken.None);

        result.Type.Should().Be(ResultType.Created);
        opened.Should().NotBeNull();
        opened!.MemberKey.Should().Be(_memberKey);
        opened.KurinKey.Should().Be(_kurinKey);
        _accessChanges.Verify(s => s.MarkUser(opened.UserKey!.Value), Times.Once);

        var entry = _journal.Entries.Should().ContainSingle().Subject;
        entry.Area.Should().Be(JournalArea.Membership);
        entry.Action.Should().Be(JournalActionRules.Membership.Joined);
        entry.KurinKey.Should().Be(_kurinKey);
        entry.SubjectKey.Should().Be(opened.MembershipKey);
        entry.SubjectMemberKey.Should().Be(_memberKey);
        entry.SubjectLabel.Should().Be("Оксана Тестова");
        entry.Changes.Should().Equal(new JournalChangeDto("kind", null, "Youth"));
    }

    [Fact]
    public async Task ACodeNobodyHas_ShouldBeRefused_WithoutOpeningAnything()
    {
        var result = await _join.Handle(
            new JoinKurinCommand(Guid.Empty, _kurinKey, null, MembershipKind.Youth, "PL-00000-00000"),
            CancellationToken.None);

        result.Type.Should().Be(ResultType.NotFound);
        result.ErrorCode.Should().Be("NoSuchCode");
        _memberships.Verify(r => r.Open(It.IsAny<Membership>()), Times.Never);
    }

    [Fact]
    public async Task NeitherAKeyNorACode_ShouldBeRefused()
    {
        var result = await _join.Handle(
            new JoinKurinCommand(Guid.Empty, _kurinKey, null), CancellationToken.None);

        result.Type.Should().Be(ResultType.BadRequest);
        result.ErrorCode.Should().Be("MembershipKeysRequired");
    }

    [Fact]
    public async Task SomeoneAlreadyHere_ShouldBeRefusedAsAConflict()
    {
        _memberships
            .Setup(r => r.GetActiveAsync(_memberKey, _kurinKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Membership { MemberKey = _memberKey, KurinKey = _kurinKey });

        var result = await _join.Handle(
            new JoinKurinCommand(Guid.Empty, _kurinKey, null, MembershipKind.Youth, Code),
            CancellationToken.None);

        result.Type.Should().Be(ResultType.Conflict);
        _memberships.Verify(r => r.Open(It.IsAny<Membership>()), Times.Never);
    }

    [Fact]
    public async Task SomeoneInASeniorKurin_ShouldNotJoinASecondOne()
    {
        _kurins
            .Setup(r => r.GetByKeyAsync(_kurinKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Kurin(42, Ulad.USP) { KurinKey = _kurinKey });
        _memberships
            .Setup(r => r.GetRecordsForMemberAsync(_memberKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new MembershipDto(Guid.NewGuid(), Guid.NewGuid(), 7, Ulad.UPS, null, null, null, MembershipKind.Youth, DateTime.UtcNow.AddYears(-1), null)]);

        var result = await _join.Handle(
            new JoinKurinCommand(_memberKey, _kurinKey, null), CancellationToken.None);

        result.Type.Should().Be(ResultType.Conflict);
        result.ErrorCode.Should().Be("SecondSeniorKurin");
        _memberships.Verify(r => r.Open(It.IsAny<Membership>()), Times.Never);
    }

    [Fact]
    public async Task TheLookup_ShouldNameTheKurinsTheyStandInNow_ByNumberOnly()
    {
        // Since requests between kurins (JOIN-01) the asking kurin has to know whom it asks — the
        // request names that kurin anyway. Still only the number: the card itself carries no kurin,
        // no contacts, and nothing about kurins they once left.
        var elsewhere = new Kurin(7);
        _kurins.Setup(r => r.GetByKeyAsync(elsewhere.KurinKey, It.IsAny<CancellationToken>())).ReturnsAsync(elsewhere);
        _memberships
            .Setup(r => r.GetActiveForMemberAsync(_memberKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new Membership { MemberKey = _memberKey, KurinKey = elsewhere.KurinKey }]);

        var result = await _lookup.Handle(
            new FindMemberByPublicIdQuery(_kurinKey, Code), CancellationToken.None);

        result.Type.Should().Be(ResultType.Success);
        result.Data!.Member.FullName.Should().Be("Оксана Тестова");
        result.Data.AlreadyInThisKurin.Should().BeFalse();
        result.Data.CurrentKurins.Should().ContainSingle().Which.Number.Should().Be(7);
        result.Data.Member.CurrentMembershipCount.Should().Be(1);

        // The card is a record with a fixed shape; this pins that nothing kurin-shaped crept into it.
        typeof(MemberCardModel).GetProperties().Select(p => p.Name)
            .Should().NotContain(name => name.Contains("Kurin", StringComparison.OrdinalIgnoreCase));

        // What the client reads: the card as it always was, with the count the kurin adds to it.
        typeof(MembershipCandidateMemberDto).GetProperties().Select(p => p.Name).Should().Equal(
            "MemberKey", "PublicId", "FirstName", "LastName", "ProfilePhotoBlobName", "CurrentMembershipCount", "FullName");
    }

    [Fact]
    public async Task TheCard_ShouldSayWhenTheyAreAlreadyHere()
    {
        _memberships
            .Setup(r => r.GetActiveForMemberAsync(_memberKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new Membership { MemberKey = _memberKey, KurinKey = _kurinKey }]);

        var result = await _lookup.Handle(
            new FindMemberByPublicIdQuery(_kurinKey, Code), CancellationToken.None);

        result.Data!.AlreadyInThisKurin.Should().BeTrue();
    }

    [Fact]
    public async Task AnUnknownCode_ShouldAnswerTheSameWayAsAMalformedOne()
    {
        var unknown = await _lookup.Handle(
            new FindMemberByPublicIdQuery(_kurinKey, "PL-00000-00000"), CancellationToken.None);
        var malformed = await _lookup.Handle(
            new FindMemberByPublicIdQuery(_kurinKey, "not-a-code"), CancellationToken.None);

        unknown.Type.Should().Be(ResultType.NotFound);
        malformed.Type.Should().Be(ResultType.NotFound);
        unknown.ErrorCode.Should().Be(malformed.ErrorCode);
    }
}

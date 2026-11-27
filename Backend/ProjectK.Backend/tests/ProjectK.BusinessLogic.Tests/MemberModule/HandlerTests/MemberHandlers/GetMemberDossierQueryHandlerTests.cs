using FluentAssertions;
using Moq;
using ProjectK.BusinessLogic.Modules.MemberModule.Features.Member;
using ProjectK.BusinessLogic.Tests.TestHelpers;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Entities.MemberModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Enums.ProbesAndBadgesModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.MemberModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.MemberModule;

namespace ProjectK.BusinessLogic.Tests.MemberModule.HandlerTests.MemberHandlers;

/// <summary>
/// The dossier is a box of folders: the index always says what is there, and a folder is opened only
/// when it is asked for. What the other modules hold is asked of them, so these tests check that the
/// contracts are called rather than that any particular table was read.
/// </summary>
public class GetMemberDossierHandlerTests
{
    private static readonly Guid MemberKey = Guid.NewGuid();
    private static readonly Guid OwnerUserKey = Guid.NewGuid();
    private static readonly Guid KurinKey = Guid.NewGuid();
    private static readonly Guid GroupKey = Guid.NewGuid();

    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<IMemberRepository> _members = new();
    private readonly Mock<IKurinModule> _memberships = new();
    private readonly Mock<IProbesAndBadgesModule> _progress = new();
    private readonly Mock<ICurrentUserContext> _currentUser = new();
    private readonly GetMemberDossierQueryHandler _handler;

    public GetMemberDossierHandlerTests()
    {
        _uow.Setup(u => u.Members).Returns(_members.Object);
        _members
            .Setup(r => r.GetByKeyAsync(MemberKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Member
            {
                MemberKey = MemberKey,
                PublicId = "PL-ABCDE-12345",
                UserKey = OwnerUserKey,
                DateOfBirth = new DateOnly(2010, 5, 17),
                FirstName = "Оксана",
                LastName = "Тестова",
                Email = "oksana@example.com",
                PhoneNumber = "0500000000",
                PlastLevelHistory = [new PlastLevelHistory(), new PlastLevelHistory()],
                MemberWarnings = [new MemberWarning()]
            });

        _memberships
            .Setup(d => d.CountForMemberAsync(MemberKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);
        _memberships
            .Setup(d => d.GetForMemberAsync(MemberKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync([Belonging(), Belonging()]);
        _progress
            .Setup(d => d.CountForMemberAsync(MemberKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(3);
        _progress
            .Setup(d => d.GetForMemberAsync(MemberKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MemberProgressDto(
                [new ProbeProgressSummaryDto("upu-1", ProbeProgressStatus.Completed, Guid.NewGuid(), null, null)],
                []));

        _currentUser.SetupGet(c => c.KurinKey).Returns(KurinKey);
        _handler = Handler(FieldAccess.SeesEverything());
    }

    private static MembershipDto Belonging() => new(
        Guid.NewGuid(), Guid.NewGuid(), 42, Ulad.UPYu, null,
        null, null, MembershipKind.Youth, DateTime.UtcNow.AddYears(-2), null);

    private Task<ServiceResult<MemberDossierDto>> Open(params string[] include)
        => _handler.Handle(new GetMemberDossierQuery(MemberKey, include), CancellationToken.None);

    [Fact]
    public async Task WithNothingAsked_ShouldReturnTheIndexAndNoContents()
    {
        var result = await Open();

        result.Type.Should().Be(ResultType.Success);
        var dossier = result.Data!;

        dossier.Profile.PublicId.Should().BeNull();
        dossier.Profile.DateOfBirth.Should().Be(new DateOnly(2010, 5, 17));
        dossier.Folders.Should().HaveCount(6);
        dossier.Memberships.Should().BeNull();
        dossier.Offices.Should().BeNull();
        dossier.Levels.Should().BeNull();
        dossier.Awards.Should().BeNull();
        dossier.Warnings.Should().BeNull();
        dossier.Progress.Should().BeNull();

        _memberships.Verify(d => d.GetForMemberAsync(MemberKey, It.IsAny<CancellationToken>()), Times.Never);
        _progress.Verify(d => d.GetForMemberAsync(MemberKey, It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task TheIndex_ShouldCountEveryFolder_IncludingTheOnesOtherModulesHold()
    {
        var dossier = (await Open()).Data!;

        var counts = dossier.Folders.ToDictionary(folder => folder.Name, folder => folder.Count);
        counts[MemberDossierFolderRules.Memberships].Should().Be(2);
        counts[MemberDossierFolderRules.Offices].Should().Be(1);
        counts[MemberDossierFolderRules.Levels].Should().Be(2);
        counts[MemberDossierFolderRules.Awards].Should().Be(0);
        counts[MemberDossierFolderRules.Warnings].Should().Be(1);
        counts[MemberDossierFolderRules.Progress].Should().Be(3);
    }

    [Fact]
    public async Task AFolderThatWasRead_ShouldNotBeCountedTwice()
    {
        var dossier = (await Open(MemberDossierFolderRules.Memberships)).Data!;

        dossier.Memberships.Should().HaveCount(2);
        dossier.Folders.Single(f => f.Name == MemberDossierFolderRules.Memberships).Count.Should().Be(2);
        _memberships.Verify(
            d => d.CountForMemberAsync(MemberKey, It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task AskingForEverything_ShouldFillEveryFolder()
    {
        var dossier = (await Open([.. MemberDossierFolderRules.All])).Data!;

        dossier.Memberships.Should().NotBeNull();
        dossier.Offices.Should().NotBeNull();
        dossier.Levels.Should().NotBeNull();
        dossier.Awards.Should().NotBeNull();
        dossier.Warnings.Should().NotBeNull();
        dossier.Progress!.Probes.Should().ContainSingle();
    }

    [Fact]
    public async Task AFolderNameNobodyKnows_ShouldBeRefused_WithoutReadingAnything()
    {
        var result = await Open("salary");

        result.Type.Should().Be(ResultType.BadRequest);
        result.ErrorCode.Should().Be("UnknownDossierFolder");
        _members.Verify(r => r.GetByKeyAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task NoSuchPerson_ShouldBeNotFound()
    {
        var result = await _handler.Handle(
            new GetMemberDossierQuery(Guid.NewGuid(), []), CancellationToken.None);

        result.Type.Should().Be(ResultType.NotFound);
    }

    [Fact]
    public async Task WithoutAKey_ShouldBeRefused()
    {
        var result = await _handler.Handle(
            new GetMemberDossierQuery(Guid.Empty, []), CancellationToken.None);

        result.Type.Should().Be(ResultType.BadRequest);
        result.ErrorCode.Should().Be("MemberKeyRequired");
    }

    [Fact]
    public async Task ThePublicCode_ShouldBeToldOnlyToItsOwner()
    {
        var owners = await Handler(FieldAccess.SeesNothing(OwnerUserKey))
            .Handle(new GetMemberDossierQuery(MemberKey, []), CancellationToken.None);

        owners.Data!.Profile.PublicId.Should().Be("PL-ABCDE-12345");
        owners.Data.Profile.DateOfBirth.Should().Be(new DateOnly(2010, 5, 17));
    }

    [Fact]
    public async Task TheDateOfBirth_ShouldFollowTheMask_ByWhereTheyStandInTheViewersKurin()
    {
        _memberships
            .Setup(d => d.GetForMemberAsync(MemberKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new MembershipDto(Guid.NewGuid(), KurinKey, 42, Ulad.UPYu, null,
                    GroupKey, "Гурток", MembershipKind.Youth, DateTime.UtcNow.AddYears(-1), null)
            ]);
        MemberFieldMaskModel MaskOver(params Guid[] groups) => new(
            Guid.NewGuid(),
            new Dictionary<MemberDataGroup, CapabilityScope> { [MemberDataGroup.BirthDate] = CapabilityScope.OwnGroup },
            groups);

        var inTheirGroup = await Handler(FieldAccess.Of(MaskOver(GroupKey)))
            .Handle(new GetMemberDossierQuery(MemberKey, []), CancellationToken.None);
        var elsewhere = await Handler(FieldAccess.Of(MaskOver(Guid.NewGuid())))
            .Handle(new GetMemberDossierQuery(MemberKey, []), CancellationToken.None);

        inTheirGroup.Data!.Profile.DateOfBirth.Should().Be(new DateOnly(2010, 5, 17));
        elsewhere.Data!.Profile.DateOfBirth.Should().BeNull();
        elsewhere.Data.Profile.PublicId.Should().BeNull();
    }

    private GetMemberDossierQueryHandler Handler(IMemberFieldAccess fieldAccess)
    {
        _memberships.Setup(d => d.GetHeldByMemberAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync([new OfficeDto()]);
        return new(_uow.Object, _memberships.Object, _progress.Object, FakeBlobReadLinks.Instance, fieldAccess, _currentUser.Object);
    }
}

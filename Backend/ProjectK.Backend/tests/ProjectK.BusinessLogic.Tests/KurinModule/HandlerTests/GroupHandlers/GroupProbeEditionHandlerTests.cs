using FluentAssertions;
using Moq;
using ProjectK.BusinessLogic.Modules.KurinModule.Features.Group;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Models.MemberModule;
using ProjectK.Common.Models.ProbesAndBadgesModule;
using ProjectK.Common.Rules.JournalModule;

namespace ProjectK.BusinessLogic.Tests.KurinModule.HandlerTests.GroupHandlers;

/// <summary>
/// A гурток chooses among the editions its край is offered, the choice goes to the Журнал дій, and
/// whoever closed a first probe is listed as staying on their own edition.
/// </summary>
public class GroupProbeEditionHandlerTests
{
    private const string New = "upyu-2026";
    private const string NewTitle = "Оновлена проба (2026)";

    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IGroupRepository> _groups = new();
    private readonly Mock<IKurinRepository> _kurins = new();
    private readonly Mock<IMembershipRepository> _memberships = new();
    private readonly Mock<IProbesCatalogService> _catalog = new();
    private readonly Mock<IJournalModule> _audit = new();
    private readonly Group _group;
    private readonly Kurin _kurin = new(47) { KraiCode = "ua" };

    public GroupProbeEditionHandlerTests()
    {
        _group = new Group("Соколи", _kurin.KurinKey);
        _unitOfWork.Setup(x => x.Groups).Returns(_groups.Object);
        _unitOfWork.Setup(x => x.Kurins).Returns(_kurins.Object);
        _unitOfWork.Setup(x => x.Memberships).Returns(_memberships.Object);
        _unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _groups.Setup(x => x.GetByKeyAsync(_group.GroupKey, It.IsAny<CancellationToken>())).ReturnsAsync(_group);
        _kurins.Setup(x => x.GetByKeyAsync(_kurin.KurinKey, It.IsAny<CancellationToken>())).ReturnsAsync(_kurin);
        _catalog.Setup(x => x.GetAll()).Returns(
        [
            Probe("probe-1", 1, null, "ua"),
            Probe("probe-2", 2, null, "ua"),
            Probe("znak-2026", 0, New, "ua", "trial"),
            Probe("probe-1-2026", 1, New, "ua", "trial"),
            Probe("pl-2027", 1, "pl-2027", "pl"),
        ]);
    }

    private static ProbeModel Probe(string id, int order, string? edition, string krai, string status = "approved") =>
        new(id, id, [new ProbePointDto($"{id}-1", "Точка")])
        {
            Order = order,
            Edition = edition,
            EditionTitle = edition == New ? NewTitle : null,
            KraiCode = krai,
            StatusCode = status
        };

    private SetGroupProbeEditionCommandHandler SetHandler() => new(_unitOfWork.Object, _catalog.Object, _audit.Object);

    [Fact]
    public async Task Set_MovesTheGroup_AndWritesTheJournal()
    {
        var result = await SetHandler().Handle(new SetGroupProbeEditionCommand(_group.GroupKey, $" {New} "), CancellationToken.None);

        result.Type.Should().Be(ResultType.Success);
        _group.ProbeEdition.Should().Be(New);
        _audit.Verify(x => x.RecordAsync(
            It.Is<KurinJournalEntryModel>(r => r.Action == JournalActionRules.Settings.GroupProbeEditionChanged
                && r.SubjectKey == _group.GroupKey && r.KurinKey == _kurin.KurinKey
                && r.Changes!.Single().From == null && r.Changes!.Single().To == NewTitle),
            It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Set_RefusesAnEditionOfAnotherKrai()
    {
        var result = await SetHandler().Handle(new SetGroupProbeEditionCommand(_group.GroupKey, "pl-2027"), CancellationToken.None);

        result.Type.Should().Be(ResultType.BadRequest);
        result.ErrorCode.Should().Be("ProbeEditionNotOffered");
        _group.ProbeEdition.Should().BeNull();
    }

    [Fact]
    public async Task Set_TakesAnEmptyChoice_AsTheUnnamedEdition_AndWritesNothingWhenNothingChanges()
    {
        var result = await SetHandler().Handle(new SetGroupProbeEditionCommand(_group.GroupKey, ""), CancellationToken.None);

        result.Type.Should().Be(ResultType.Success);
        _audit.Verify(x => x.RecordAsync(It.IsAny<KurinJournalEntryModel>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Get_OffersTheKraisEditions_AndSaysWhereEachYouthStands()
    {
        var held = Guid.NewGuid();
        var free = Guid.NewGuid();
        var staff = Guid.NewGuid();
        _groups.Setup(x => x.GetAllAsync(_kurin.KurinKey, It.IsAny<CancellationToken>())).ReturnsAsync([_group]);
        _memberships.Setup(x => x.GetRecordsInKurinAsync(_kurin.KurinKey, It.IsAny<CancellationToken>())).ReturnsAsync(
        [
            new KurinMembershipModel(Guid.NewGuid(), held, _group.GroupKey, MembershipKind.Youth, DateTime.UtcNow, null),
            new KurinMembershipModel(Guid.NewGuid(), free, _group.GroupKey, MembershipKind.Youth, DateTime.UtcNow, null),
            new KurinMembershipModel(Guid.NewGuid(), staff, _group.GroupKey, MembershipKind.Staff, DateTime.UtcNow, null),
            new KurinMembershipModel(Guid.NewGuid(), Guid.NewGuid(), _group.GroupKey, MembershipKind.Youth, DateTime.UtcNow, DateTime.UtcNow),
        ]);
        var holds = new Mock<IProbesAndBadgesModule>();
        holds.Setup(x => x.GetMemberProbeEditionsAsync(It.Is<IReadOnlyCollection<Guid>>(keys => keys.Count == 2), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, MemberProbeEditionModel> { [held] = new(held, null, "probe-1", IsBound: true) });
        var members = new Mock<IMemberModule>();
        members.Setup(x => x.GetByKeysAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync(
        [
            new MemberSummaryModel(held, null, "Олесь", "Коваль", "olesj@example.com", null),
            new MemberSummaryModel(free, null, "Ірина", "Бойко", "iryna@example.com", null),
        ]);
        var access = new Mock<IResourceAccessService>();
        access.Setup(x => x.CheckAccessAsync(ResourceType.GroupProbeEdition, ResourceAction.Update, _group.GroupKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ResourceAccessDecisionModel.Allow());

        var result = await new GetKurinProbeEditionsQueryHandler(_unitOfWork.Object, Standings(holds.Object, members.Object, access.Object))
            .Handle(new GetKurinProbeEditionsQuery(_kurin.KurinKey), CancellationToken.None);

        var dto = result.Data!;
        dto.Editions.Select(e => e.Id).Should().Equal(null, New);
        dto.Editions.Select(e => e.Title).Should().Equal(null, NewTitle);
        dto.Editions[1].IsTrial.Should().BeTrue();
        dto.Editions[1].ProbeTitles.Should().Equal("znak-2026", "probe-1-2026");
        var group = dto.Groups.Should().ContainSingle().Subject;
        group.Edition.Should().BeNull();
        group.CanChange.Should().BeTrue();
        group.Members.Should().Equal(
            new GroupMemberStandingDto(free, "Ірина Бойко", HasStarted: false, Edition: null, ProbeTitle: null, IsHeld: false),
            new GroupMemberStandingDto(held, "Олесь Коваль", HasStarted: true, Edition: null, ProbeTitle: "probe-1", IsHeld: true));
    }

    [Fact]
    public async Task Get_ShowsAnEditionGoneFromTheCatalogue_AsTheUnnamedOne()
    {
        _group.ProbeEdition = "upyu-2030";
        _groups.Setup(x => x.GetAllAsync(_kurin.KurinKey, It.IsAny<CancellationToken>())).ReturnsAsync([_group]);
        _memberships.Setup(x => x.GetRecordsInKurinAsync(_kurin.KurinKey, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var holds = new Mock<IProbesAndBadgesModule>();
        holds.Setup(x => x.GetMemberProbeEditionsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, MemberProbeEditionModel>());
        var access = new Mock<IResourceAccessService>();
        access.Setup(x => x.CheckAccessAsync(It.IsAny<ResourceType>(), It.IsAny<ResourceAction>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ResourceAccessDecisionModel.Allow());

        var result = await new GetKurinProbeEditionsQueryHandler(_unitOfWork.Object, Standings(holds.Object, Mock.Of<IMemberModule>(), access.Object))
            .Handle(new GetKurinProbeEditionsQuery(_kurin.KurinKey), CancellationToken.None);

        result.Data!.Groups.Single().Edition.Should().BeNull();
    }
    [Fact]
    public async Task GetForGroup_AnswersWithThatGroupOnly()
    {
        var other = new Group("Вовки", _kurin.KurinKey);
        _groups.Setup(x => x.GetAllAsync(_kurin.KurinKey, It.IsAny<CancellationToken>())).ReturnsAsync([_group, other]);
        _memberships.Setup(x => x.GetRecordsInKurinAsync(_kurin.KurinKey, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var holds = new Mock<IProbesAndBadgesModule>();
        holds.Setup(x => x.GetMemberProbeEditionsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, MemberProbeEditionModel>());
        var access = new Mock<IResourceAccessService>();
        access.Setup(x => x.CheckAccessAsync(ResourceType.GroupProbeEdition, ResourceAction.Update, _group.GroupKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ResourceAccessDecisionModel.Allow());

        var result = await new GetGroupProbeEditionsQueryHandler(_unitOfWork.Object, Standings(holds.Object, Mock.Of<IMemberModule>(), access.Object))
            .Handle(new GetGroupProbeEditionsQuery(_group.GroupKey), CancellationToken.None);

        result.Type.Should().Be(ResultType.Success);
        result.Data!.Editions.Select(e => e.Id).Should().Equal(null, New);
        var group = result.Data.Groups.Should().ContainSingle().Subject;
        group.GroupKey.Should().Be(_group.GroupKey);
        group.CanChange.Should().BeTrue();
    }

    [Fact]
    public async Task GetForGroup_AnUnknownGroup_IsNotFound()
    {
        var result = await new GetGroupProbeEditionsQueryHandler(_unitOfWork.Object, Standings(Mock.Of<IProbesAndBadgesModule>(), Mock.Of<IMemberModule>(), Mock.Of<IResourceAccessService>()))
            .Handle(new GetGroupProbeEditionsQuery(Guid.NewGuid()), CancellationToken.None);

        result.Type.Should().Be(ResultType.NotFound);
    }

    private ProbeEditionStandingService Standings(IProbesAndBadgesModule holds, IMemberModule members, IResourceAccessService access) =>
        new(_catalog.Object, holds, members, access, new MembershipService(_unitOfWork.Object));
}

using FluentAssertions;
using Moq;
using ProjectK.BusinessLogic.Modules.AgendaModule.Features.Agenda;
using ProjectK.BusinessLogic.Modules.AgendaModule.Models;
using ProjectK.BusinessLogic.Modules.AgendaModule.Services;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.BusinessLogic.Tests.TestHelpers;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.AgendaModule;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Entities.KurinModule.Tags;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.KurinModule;

namespace ProjectK.BusinessLogic.Tests.AgendaModule;

public class GetAssignTargetsHandlerTests
{
    private const CapabilityReach K = CapabilityReach.Kurin;
    private const CapabilityReach G = CapabilityReach.OwnGroup;
    private const CapabilityReach N = CapabilityReach.None;

    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<IMembershipDirectory> _people = new();
    private readonly Mock<IAgendaAccessService> _access = new();
    private readonly Mock<IGroupRepository> _groupRepo = new();
    private readonly Mock<ILeadershipRepository> _leadershipRepo = new();
    private readonly Mock<IKurinTagRepository> _tagRepo = new();
    private readonly Mock<IKurinTagDirectory> _tags = new();
    private readonly KurinTag _novices;
    private readonly GetAssignTargetsQueryHandler _handler;

    private readonly Guid _kurinKey = Guid.NewGuid();
    private readonly Guid _g1 = Guid.NewGuid();
    private readonly Guid _g2 = Guid.NewGuid();
    private readonly Guid _viewerUserKey = Guid.NewGuid();
    private readonly Guid _inG1 = Guid.NewGuid();
    private readonly Guid _inG2 = Guid.NewGuid();
    private readonly Guid _viewerMemberKey = Guid.NewGuid();
    private readonly Guid _kv = Guid.NewGuid();
    private readonly Guid _g1Provid = Guid.NewGuid();
    private readonly Guid _g2Provid = Guid.NewGuid();
    private readonly Guid _kvStaff = Guid.NewGuid();
    private readonly Guid _loner = Guid.NewGuid();

    public GetAssignTargetsHandlerTests()
    {
        var groups = new List<Group>
        {
            new("Gurtok 1", _kurinKey) { GroupKey = _g1 },
            new("Gurtok 2", _kurinKey) { GroupKey = _g2 }
        };
        var members = new List<KurinPersonModel>
        {
            KurinPeople.Of(_inG1, null, _kurinKey, _g1, "A", "One", "a@example.com", null),
            KurinPeople.Of(_inG2, null, _kurinKey, _g2, "B", "Two", "b@example.com", null),
            KurinPeople.Of(_viewerMemberKey, _viewerUserKey, _kurinKey, _g2, "C", "Viewer", "c@example.com", null),
            KurinPeople.Of(_kvStaff, null, _kurinKey, null, "D", "Staff", "d@example.com", null),
            KurinPeople.Of(_loner, null, _kurinKey, null, "E", "Loner", "e@example.com", null)
        };

        _uow.Setup(u => u.Groups).Returns(_groupRepo.Object);
        _uow.Setup(u => u.Leaderships).Returns(_leadershipRepo.Object);
        _groupRepo.Setup(r => r.GetAllAsync(_kurinKey, It.IsAny<CancellationToken>())).ReturnsAsync(groups);
        _people.Setup(r => r.GetPeopleInKurinAsync(_kurinKey, It.IsAny<CancellationToken>())).ReturnsAsync(members);
        _leadershipRepo.Setup(r => r.GetLeadershipRefsForKurinAsync(_kurinKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new LeadershipRefModel(_kv, LeadershipType.KV, null),
                new LeadershipRefModel(_g1Provid, LeadershipType.Group, _g1),
                new LeadershipRefModel(_g2Provid, LeadershipType.Group, _g2)
            });

        _leadershipRepo.Setup(r => r.GetActiveMemberKeysForLeadershipAsync(_kv, It.IsAny<CancellationToken>())).ReturnsAsync([_kvStaff]);
        _novices = new KurinTag { KurinKey = _kurinKey, Name = "Новики", ColorHex = "#2F855A" };
        _uow.Setup(u => u.KurinTags).Returns(_tagRepo.Object);
        _tagRepo.Setup(r => r.GetForKurinAsync(_kurinKey, It.IsAny<CancellationToken>())).ReturnsAsync([_novices]);
        _tags.Setup(t => t.GetTagsAsync(_kurinKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new ProjectK.Common.Models.KurinModule.KurinTagSummaryModel(_novices.KurinTagKey, _novices.Name, _novices.ColorHex)]);
        TagsOn(true);

        _handler = new GetAssignTargetsQueryHandler(_people.Object, _access.Object, _tags.Object, KurinDirectories.Over(_uow.Object), new OfficeDirectory(_uow.Object));
    }

    private void Reach(CapabilityReach kurin, CapabilityReach groups, CapabilityReach members, CapabilityReach provid, params Guid[] led) =>
        _access.Setup(a => a.GetAssignReachAsync(_kurinKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AgendaAssignReachModel(kurin, groups, members, provid, led.ToHashSet(), _viewerUserKey));

    private void TagReach(CapabilityReach tags) =>
        _access.Setup(a => a.GetAssignReachAsync(_kurinKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AgendaAssignReachModel(N, N, N, N, new HashSet<Guid>(), _viewerUserKey, tags));

    private void TagsOn(bool enabled) =>
        _tags.Setup(v => v.IsEnabledAsync(_kurinKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(enabled);

    /// <summary>
    /// People in no гурток are picked one by one: a КВ member under the КВ, anyone else in a list of
    /// their own — in a senior kurin that list is everyone.
    /// </summary>
    [Fact]
    public async Task Handle_ListsPeopleOutsideGurtky_TheKvUnderTheKv_TheRestOnTheirOwn()
    {
        Reach(K, K, K, K);

        var result = await _handler.Handle(new GetAssignTargetsQuery(_kurinKey), default);

        result.Data!.KurinLeaderships.Single().Members.Should().ContainSingle()
            .Which.Should().Match<AgendaMemberTargetDto>(m => m.MemberKey == _kvStaff && m.CanTarget);
        result.Data.UnplacedMembers.Select(m => m.MemberKey).Should().Equal(_loner);
    }

    [Fact]
    public async Task Handle_ForOwnGroupReach_OffersNobodyOutsideGurtky()
    {
        Reach(N, G, G, G, _g1);

        var result = await _handler.Handle(new GetAssignTargetsQuery(_kurinKey), default);

        result.Data!.UnplacedMembers.Should().BeEmpty();
        result.Data.KurinLeaderships.Single().Members.Should().OnlyContain(m => !m.CanTarget);
    }

    /// <summary>Someone who may aim only at tags can still raise items: the tree offers the tags and nothing else.</summary>
    [Fact]
    public async Task Handle_ForTagReachAlone_OffersTheTags()
    {
        TagReach(K);

        var result = await _handler.Handle(new GetAssignTargetsQuery(_kurinKey), default);

        result.Type.Should().Be(ResultType.Success);
        result.Data!.Tags.Should().ContainSingle().Which.Name.Should().Be("Новики");
        result.Data.CanTargetKurin.Should().BeFalse();
        result.Data.Groups.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_OffersNoTags_WhileTheKurinHasThemOff_OrThePolicyGivesNone()
    {
        TagReach(K);
        TagsOn(false);
        (await _handler.Handle(new GetAssignTargetsQuery(_kurinKey), default)).Data!.Tags.Should().BeEmpty();

        TagsOn(true);
        Reach(K, K, K, K);
        (await _handler.Handle(new GetAssignTargetsQuery(_kurinKey), default)).Data!.Tags.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_ForWholeKurinReach_OffersEverything()
    {
        Reach(K, K, K, K);

        var result = await _handler.Handle(new GetAssignTargetsQuery(_kurinKey), default);

        result.Type.Should().Be(ResultType.Success);
        result.Data!.CanTargetKurin.Should().BeTrue();
        result.Data.KurinLeaderships.Should().ContainSingle().Which.CanTarget.Should().BeTrue();
        result.Data.Groups.Should().HaveCount(2);
        result.Data.Groups.Should().OnlyContain(g => g.CanTargetGroup && g.Leadership!.CanTarget && g.Members.All(m => m.CanTarget));
    }

    [Fact]
    public async Task Handle_ForOwnGroupReach_OffersOnlyTheLedGroup_ItsProvidAndPeople_AndTheViewerHimself()
    {
        Reach(N, G, G, G, _g1);

        var result = await _handler.Handle(new GetAssignTargetsQuery(_kurinKey), default);

        result.Data!.CanTargetKurin.Should().BeFalse();
        result.Data.KurinLeaderships.Should().ContainSingle().Which.CanTarget.Should().BeFalse();

        var led = result.Data.Groups.Single(g => g.GroupKey == _g1);
        led.CanTargetGroup.Should().BeTrue();
        led.Leadership!.CanTarget.Should().BeTrue();
        led.Members.Should().ContainSingle().Which.CanTarget.Should().BeTrue();

        // His own гурток is listed only for himself: an own-group grant always covers one's own record.
        var own = result.Data.Groups.Single(g => g.GroupKey == _g2);
        own.CanTargetGroup.Should().BeFalse();
        own.Leadership!.CanTarget.Should().BeFalse();
        own.Members.Single(m => m.MemberKey == _viewerMemberKey).CanTarget.Should().BeTrue();
        own.Members.Single(m => m.MemberKey == _inG2).CanTarget.Should().BeFalse();
    }

    // Each kind of target is its own row: people kurin-wide without any гурток or провід.
    [Fact]
    public async Task Handle_ForMembersOnly_ListsEveryGroupForItsPeople_WithNothingElsePickable()
    {
        Reach(N, N, K, N);

        var result = await _handler.Handle(new GetAssignTargetsQuery(_kurinKey), default);

        result.Data!.CanTargetKurin.Should().BeFalse();
        result.Data.Groups.Should().HaveCount(2);
        result.Data.Groups.Should().OnlyContain(g => !g.CanTargetGroup && !g.Leadership!.CanTarget && g.Members.All(m => m.CanTarget));
    }

    [Fact]
    public async Task Handle_LeavesOutAGroupWithNothingToPick()
    {
        Reach(N, G, N, N, _g1);

        var result = await _handler.Handle(new GetAssignTargetsQuery(_kurinKey), default);

        result.Data!.Groups.Should().ContainSingle().Which.GroupKey.Should().Be(_g1);
        result.Data.Groups.Single().Members.Should().OnlyContain(m => !m.CanTarget);
    }

    [Fact]
    public async Task Handle_WhenThePolicyLetsTheUserAssignNothing_IsForbidden()
    {
        Reach(N, N, N, N);

        var result = await _handler.Handle(new GetAssignTargetsQuery(_kurinKey), default);

        result.Type.Should().Be(ResultType.Forbidden);
        result.ErrorCode.Should().Be("AgendaAuthorForbidden");
    }
}

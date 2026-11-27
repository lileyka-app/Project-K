using FluentAssertions;
using Moq;
using ProjectK.BusinessLogic.Modules.AgendaModule.Rules;
using ProjectK.BusinessLogic.Modules.AgendaModule.Services;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Entities.AgendaModule;
using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Extensions;
using ProjectK.Common.Models.KurinModule;

namespace ProjectK.BusinessLogic.Tests.AgendaModule;

/// <summary>
/// The calendar and the board used to read the whole kurin to label a few assignments. These pin
/// down what is read instead: the people the items name, and everyone only when everyone has a row.
/// </summary>
public sealed class AgendaPeopleTests
{
    private static readonly Guid Kurin = Guid.NewGuid();

    private static AgendaItem Item(Guid createdBy, params AgendaAssignment[] assignments) => new()
    {
        KurinKey = Kurin,
        CreatedByUserKey = createdBy,
        Assignments = assignments.ToList()
    };

    private static AgendaAssignment Target(AgendaTargetType type, Guid key, AgendaCompletionMode mode = AgendaCompletionMode.Shared) =>
        new() { TargetType = type, TargetKey = key, CompletionMode = mode };

    [Fact]
    public void ToLabel_NamesTheMembersTargeted_TheAuthors_AndAGroupDoneEachOnTheirOwn()
    {
        var author = Guid.NewGuid();
        var mover = Guid.NewGuid();
        var member = Guid.NewGuid();
        var groupShared = Guid.NewGuid();
        var groupPerMember = Guid.NewGuid();
        var shared = Target(AgendaTargetType.Group, groupShared);
        shared.StatusChangedByUserKey = mover;

        var selection = AgendaMemberSelectionRules.ToLabel([
            Item(author, Target(AgendaTargetType.Member, member), shared, Target(AgendaTargetType.Group, groupPerMember, AgendaCompletionMode.PerMember))
        ]);

        selection.Should().NotBeNull();
        selection!.MemberKeys.Should().Equal(member);
        selection.GroupKeys.Should().ContainSingle("a гурток closed as a whole is a label, its people are not listed").Which.Should().Be(groupPerMember);
        selection.AccountKeys.Should().BeEquivalentTo([author, mover]);
    }

    [Fact]
    public void ToLabel_NeedsEveryone_WhenTheWholeKurinIsDoneEachOnTheirOwn()
    {
        var selection = AgendaMemberSelectionRules.ToLabel([Item(Guid.NewGuid(), Target(AgendaTargetType.Kurin, Kurin, AgendaCompletionMode.PerMember))]);

        selection.Should().BeNull();
    }

    [Fact]
    public void ToLabel_ForAWholeKurinTargetClosedAsOne_ReadsNobodyForIt()
    {
        var author = Guid.NewGuid();

        var selection = AgendaMemberSelectionRules.ToLabel([Item(author, Target(AgendaTargetType.Kurin, Kurin))]);

        selection.Should().NotBeNull();
        selection!.MemberKeys.Should().BeEmpty();
        selection.GroupKeys.Should().BeEmpty();
        selection.AccountKeys.Should().Equal(author);
    }

    [Fact]
    public void ToNotify_ReachesTheMembersAndGroupsAimedAt_AndEveryoneOnlyForTheKurin()
    {
        var member = Guid.NewGuid();
        var group = Guid.NewGuid();

        var some = AgendaMemberSelectionRules.ToNotify(Item(Guid.NewGuid(), Target(AgendaTargetType.Member, member), Target(AgendaTargetType.Group, group)));
        var everyone = AgendaMemberSelectionRules.ToNotify(Item(Guid.NewGuid(), Target(AgendaTargetType.Group, group), Target(AgendaTargetType.Kurin, Kurin)));

        some.Should().NotBeNull();
        some!.MemberKeys.Should().Equal(member);
        some.GroupKeys.Should().Equal(group);
        some.AccountKeys.Should().BeEmpty();
        everyone.Should().BeNull();
    }

    [Fact]
    public async Task ReadAsync_AsksForTheSelection_AndForTheKurinOnlyWithoutOne()
    {
        var directory = new Mock<IMembershipDirectory>();
        directory.Setup(d => d.GetMembersInKurinAsync(Kurin, It.IsAny<MemberSelectionModel>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        directory.Setup(d => d.GetMembersInKurinAsync(Kurin, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var selection = new MemberSelectionModel([Guid.NewGuid()], [], []);

        await directory.Object.ReadMembersAsync(Kurin, selection, CancellationToken.None);
        directory.Verify(d => d.GetMembersInKurinAsync(Kurin, selection, It.IsAny<CancellationToken>()), Times.Once);
        directory.Verify(d => d.GetMembersInKurinAsync(Kurin, It.IsAny<CancellationToken>()), Times.Never);

        await directory.Object.ReadMembersAsync(Kurin, null, CancellationToken.None);
        directory.Verify(d => d.GetMembersInKurinAsync(Kurin, It.IsAny<CancellationToken>()), Times.Once);
    }
}

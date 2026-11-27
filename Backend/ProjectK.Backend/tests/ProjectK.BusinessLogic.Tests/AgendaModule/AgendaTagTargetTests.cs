using FluentAssertions;
using ProjectK.BusinessLogic.Modules.AgendaModule.Features;
using ProjectK.BusinessLogic.Modules.AgendaModule.Rules;
using ProjectK.BusinessLogic.Modules.AgendaModule.Services;
using ProjectK.Common.Entities.AgendaModule;
using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Extensions;
using ProjectK.Common.Models.AgendaModule;
using ProjectK.Common.Rules.AgendaModule;

namespace ProjectK.BusinessLogic.Tests.AgendaModule;

/// <summary>
/// An item aimed at a tag reaches whoever carries the tag at the time it is read — like a гурток,
/// so someone given the tag later finds what was assigned to it, and someone without it never does.
/// </summary>
public class AgendaTagTargetTests
{
    private static readonly Guid KurinKey = Guid.NewGuid();
    private static readonly Guid Novices = Guid.NewGuid();

    private static AgendaItem AimedAt(AgendaTargetType type, Guid key)
    {
        var item = new AgendaItem { KurinKey = KurinKey, Title = "Сходини новиків" };
        item.Assignments.Add(new AgendaAssignment { AgendaItem = item, TargetType = type, TargetKey = key });
        return item;
    }

    private static AgendaViewerScopeModel Viewer(params Guid[] tags) =>
        new(KurinKey, Guid.NewGuid(), Guid.NewGuid(), [], [], false, tags);

    [Fact]
    public void AnItemAimedAtATag_ReachesWhoeverCarriesIt_AndNobodyElse()
    {
        var item = AimedAt(AgendaTargetType.Tag, Novices);

        AgendaVisibilityRules.IsVisible(item, Viewer(Novices)).Should().BeTrue();
        AgendaVisibilityRules.IsVisible(item, Viewer(Guid.NewGuid())).Should().BeFalse();
        AgendaVisibilityRules.IsVisible(item, Viewer()).Should().BeFalse();
    }

    [Fact]
    public void AViewerWithoutTagKeys_IsReachedByNoTag()
    {
        var item = AimedAt(AgendaTargetType.Tag, Novices);
        var noTags = new AgendaViewerScopeModel(KurinKey, Guid.NewGuid(), Guid.NewGuid(), [], [], false);

        AgendaVisibilityRules.IsVisible(item, noTags).Should().BeFalse();
    }

    [Fact]
    public void TheCarrierIsOneOfThePeopleTheTargetStandsFor()
    {
        var item = AimedAt(AgendaTargetType.Tag, Novices);
        var carrier = new AgendaViewerContextModel(KurinKey, Guid.NewGuid(), Guid.NewGuid(), null, [], [], false, false, ViewerTagKeysOrNull: [Novices]);
        var other = carrier with { ViewerTagKeysOrNull = [] };

        AgendaCompletionRules.IsIn(item.Assignments.Single(), carrier).Should().BeTrue();
        AgendaCompletionRules.IsIn(item.Assignments.Single(), other).Should().BeFalse();
    }

    /// <summary>
    /// A task done «кожному окремо» for a tag names its carriers only as far as the viewer may see tags:
    /// whoever oversees the task but is shown no tags learns neither the names nor how many there are.
    /// </summary>
    [Theory]
    [InlineData(CapabilityScope.None, new string[0])]
    [InlineData(CapabilityScope.OwnGroup, new[] { "Сокіл" })]
    [InlineData(CapabilityScope.Kurin, new[] { "Ведмідь", "Сокіл" })]
    public void PerPersonParts_OfATagTarget_ShowOnlyCarriersTheViewerMaySee(CapabilityScope reach, string[] expected)
    {
        var sokoly = Guid.NewGuid();
        var vedmedi = Guid.NewGuid();
        var sokil = Guid.NewGuid();
        var vedmid = Guid.NewGuid();
        var item = new AgendaItem { KurinKey = KurinKey, Title = "Підготувати сходини", Kind = AgendaItemKind.Task, CreatedByUserKey = Guid.NewGuid() };
        item.Assignments.Add(new AgendaAssignment
        {
            AgendaItem = item,
            TargetType = AgendaTargetType.Tag,
            TargetKey = Novices,
            CompletionMode = AgendaCompletionMode.PerMember
        });
        var roster = new AgendaRosterModel(
            new Dictionary<Guid, Guid?> { [sokil] = sokoly, [vedmid] = vedmedi },
            new Dictionary<Guid, IReadOnlyList<Guid>>(),
            new Dictionary<Guid, IReadOnlyList<Guid>> { [Novices] = [sokil, vedmid] });
        var overseer = new AgendaViewerContextModel(KurinKey, Guid.NewGuid(), Guid.NewGuid(), null, [sokoly], [], true, true, TagCarriersReach: reach);

        var dto = AgendaItemMapping.Create(item, overseer, "Весь курінь",
            new Dictionary<Guid, string>(), new Dictionary<Guid, string> { [sokil] = "Сокіл", [vedmid] = "Ведмідь" },
            new Dictionary<Guid, string>(), new Dictionary<Guid, string>(), new Dictionary<Guid, AgendaCategory>(), roster)
            .Assignments.Single();

        dto.PeopleCount.Should().Be(expected.Length);
        (dto.Parts ?? []).Select(part => part.Name).Should().BeEquivalentTo(expected);
    }

    [Fact]
    public void ATagTarget_IsNamedForEveryoneCarryingIt()
    {
        AgendaNameRules.TagLabel("Новики").Should().Be("Усі з тегом «Новики»");
    }
}

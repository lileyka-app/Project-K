using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.API.Tests.Security;

/// <summary>
/// Who may touch точкування. The table of гуртки is everyone's; a
/// youth's points are his own and his гурток's провід's, so a gap here shows the whole kurin who
/// scored what.
/// </summary>
public class ScoreGrantsTests
{
    private static readonly ResourceAction[] Keeping =
        [ResourceAction.Read, ResourceAction.Create, ResourceAction.Update, ResourceAction.Delete];

    private static Scope? Widest(string role, ResourceType resource, ResourceAction action) =>
        RolePermissionRules.WidestScope(RolePermissionRules.Resolve([role]), resource, action);

    [Theory]
    [InlineData("Member")]
    [InlineData("Group.Pysar")]
    [InlineData("Kurin.Skarbnyk")]
    public void Others_SeeTheTable_AndOnlyTheirOwnPoints(string role)
    {
        Assert.Equal(Scope.KurinWide, Widest(role, ResourceType.KurinScore, ResourceAction.Read));
        Assert.Equal(Scope.Own, Widest(role, ResourceType.GroupScore, ResourceAction.Read));
        Assert.Null(Widest(role, ResourceType.GroupScore, ResourceAction.Create));
        Assert.Null(Widest(role, ResourceType.KurinScore, ResourceAction.Manage));
        Assert.Null(Widest(role, ResourceType.KurinScorePrivate, ResourceAction.Read));
    }

    [Theory]
    [InlineData("Group.Suddya")]
    [InlineData("Group.Hurtkoviy")]
    [InlineData("KV.Vykhovnyk")]
    [InlineData("KV.Instruktor")]
    public void TheGurtoksScorers_ScoreTheirOwnGurtok(string role)
    {
        foreach (var action in Keeping)
        {
            Assert.Equal(Scope.OwnGroups, Widest(role, ResourceType.GroupScore, action));
        }

        Assert.Null(Widest(role, ResourceType.KurinScore, ResourceAction.Manage));
    }

    [Theory]
    [InlineData("Kurin.Suddya")]
    [InlineData("Kurin.Kurinnuy")]
    [InlineData("KV.Zvyazkovyi")]
    public void TheKurinsScorers_ScoreEveryGurtok(string role)
    {
        foreach (var action in Keeping)
        {
            Assert.Equal(Scope.KurinWide, Widest(role, ResourceType.GroupScore, action));
        }
    }

    [Theory]
    [InlineData("Kurin.Suddya", Scope.KurinWide)]
    [InlineData("KV.Zvyazkovyi", Scope.KurinWide)]
    [InlineData("Kurin.Kurinnuy", null)]
    [InlineData("Group.Suddya", null)]
    [InlineData("KV.Vykhovnyk", null)]
    [InlineData("KV.Instruktor", null)]
    public void OnlyTheKurinsSuddyaAndTheZvyazkovyi_SetTheRules(string role, Scope? expected)
    {
        Assert.Equal(expected, Widest(role, ResourceType.KurinScore, ResourceAction.Manage));
    }

    [Theory]
    [InlineData("KV.Vykhovnyk", Scope.KurinWide)]
    [InlineData("KV.Instruktor", Scope.KurinWide)]
    [InlineData("KV.Zvyazkovyi", Scope.KurinWide)]
    [InlineData("Kurin.Suddya", null)]
    [InlineData("Kurin.Kurinnuy", null)]
    [InlineData("Member", null)]
    public void OnlyTheKV_KeepsItsPrivateScore(string role, Scope? expected)
    {
        foreach (var action in Keeping)
        {
            Assert.Equal(expected, Widest(role, ResourceType.KurinScorePrivate, action));
        }
    }

    // A суддя keeps everything the bare провід office had, the default assigning reach of his провід included.
    [Theory]
    [InlineData("Group.Suddya", Scope.OwnGroups)]
    [InlineData("Kurin.Suddya", Scope.KurinWide)]
    public void TheSuddya_KeepsHisProvidsGrants(string role, Scope planningScope)
    {
        Assert.Equal(planningScope, Widest(role, ResourceType.PlanningSession, ResourceAction.Create));
        Assert.Equal(planningScope, Widest(role, ResourceType.AgendaItem, ResourceAction.Create));
    }
}

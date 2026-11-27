using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Extensions;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.API.Tests.Security;

/// <summary>
/// The kurin's «Права й видимість»: defaults, the overlay of what a kurin set, how it turns into
/// permissions, and what may and may not be stored.
/// </summary>
public class KurinAccessPolicyTests
{
    private static readonly string Zvyazkovyi = SystemRoleRules.ForOffice(LeadershipType.KV, LeadershipRole.Zvyazkovyi);
    private static readonly string Vykhovnyk = SystemRoleRules.ForOffice(LeadershipType.KV, LeadershipRole.Vykhovnyk);
    private static readonly string Hurtkovyy = SystemRoleRules.ForOffice(LeadershipType.Group, LeadershipRole.Hurtkoviy);

    private static IEnumerable<string> EveryRole() =>
        LeadershipOfficeRules.All()
            .Select(office => SystemRoleRules.ForOffice(office.Type, office.Role))
            .Append(SystemRoleRules.Member)
            .Append(SystemRoleRules.Admin);

    private static Dictionary<string, IReadOnlyDictionary<string, string?>> Matrix(
        params (KurinCapability Capability, PolicyAudience Audience, CapabilityScope Reach)[] cells) =>
        cells
            .GroupBy(cell => cell.Capability)
            .ToDictionary(
                row => row.Key.ToString(),
                row => (IReadOnlyDictionary<string, string?>)row.ToDictionary(
                    cell => cell.Audience.ToString(),
                    cell => (string?)cell.Reach.ToString()));

    private static KurinAccessPolicyModel Set(params (KurinCapability, PolicyAudience, CapabilityScope)[] cells) =>
        KurinAccessPolicyModel.FromMatrix(Matrix(cells));

    // Every cell a kurin may change, opened to the whole kurin.
    private static KurinAccessPolicyModel WideOpen() =>
        Set(KurinCapabilityRules.All
            .SelectMany(descriptor => KurinCapabilityRules.Audiences
                .Where(audience => !descriptor.IsLocked(audience))
                .Select(audience => (descriptor.Key, audience, CapabilityScope.Kurin)))
            .ToArray());

    // Every cell a kurin may change, closed.
    private static KurinAccessPolicyModel Closed() =>
        Set(KurinCapabilityRules.All
            .SelectMany(descriptor => KurinCapabilityRules.Audiences
                .Where(audience => !descriptor.IsLocked(audience))
                .Select(audience => (descriptor.Key, audience, CapabilityScope.None)))
            .ToArray());

    [Fact]
    public void EveryCapability_HasOneRow_WithADefaultForEveryAudience()
    {
        Assert.Equal(Enum.GetValues<KurinCapability>(), KurinCapabilityRules.All.Select(descriptor => descriptor.Key));
        Assert.All(KurinCapabilityRules.All, descriptor =>
            Assert.Equal(Enum.GetValues<PolicyAudience>(), descriptor.Defaults.Keys.Order()));
    }

    [Fact]
    public void TheZvyazkovyi_IsLockedToTheWholeKurin_OnEverything()
    {
        Assert.All(KurinCapabilityRules.All, descriptor =>
        {
            Assert.True(descriptor.IsLocked(PolicyAudience.Zvyazkovyi));
            Assert.Equal(CapabilityScope.Kurin, descriptor.Defaults[PolicyAudience.Zvyazkovyi]);
        });
    }

    [Fact]
    public void OnlyDataRows_LetTheYouthColumnBeSet_AndActionsNeverReachYouths()
    {
        Assert.All(KurinCapabilityRules.All, descriptor =>
        {
            // Seeing tags is data about a person too: a kurin may show everyone the table with tags.
            Assert.Equal(
                descriptor.Group == CapabilityGroup.MemberData || descriptor.Key == KurinCapability.SeeTags,
                descriptor.YouthConfigurable);
            if (!descriptor.YouthConfigurable)
            {
                Assert.Equal(CapabilityScope.None, descriptor.Defaults[PolicyAudience.Youth]);
                Assert.True(descriptor.IsLocked(PolicyAudience.Youth));
            }
        });
    }

    [Theory]
    [InlineData(ResourceType.Group)]
    [InlineData(ResourceType.PlanningSession)]
    public void ConfigurableCapabilities_NeverTouchCoarsePolicyResources(ResourceType coarse)
    {
        // The coarse request policies (RequireKurinManagement, RequireGroupLeadership, planning
        // authoring) are decided from roles alone, without a kurin. A capability on these resources
        // would make them disagree with the resource check.
        Assert.DoesNotContain(KurinCapabilityRules.All, descriptor => descriptor.Resource == coarse);

        foreach (var role in EveryRole())
        {
            foreach (var action in Enum.GetValues<ResourceAction>())
            {
                var byDefault = RolePermissionRules.WidestScope(RolePermissionRules.Resolve([role]), coarse, action);
                Assert.Equal(byDefault, RolePermissionRules.WidestScope(RolePermissionRules.Resolve([role], WideOpen()), coarse, action));
                Assert.Equal(byDefault, RolePermissionRules.WidestScope(RolePermissionRules.Resolve([role], Closed()), coarse, action));
            }
        }
    }

    [Fact]
    public void Resolve_WithoutAPolicy_IsTheDefaultPolicy()
    {
        foreach (var role in EveryRole())
        {
            Assert.Equal(
                RolePermissionRules.Resolve([role], KurinAccessPolicyModel.Default).ToHashSet(),
                RolePermissionRules.Resolve([role]).ToHashSet());
        }
    }

    [Fact]
    public void StaticGrants_HoldNoConfigurablePair_ButTheSelfServiceOnes()
    {
        foreach (var role in EveryRole().Where(role => role != SystemRoleRules.Admin))
        {
            var offending = RolePermissionRules.StaticGrants([role])
                .Where(grant => grant.Scope != Scope.Own && KurinCapabilityRules.IsConfigurable(grant.Resource, grant.Action))
                .Select(grant => grant.ToClaimValue())
                .ToList();

            Assert.True(offending.Count == 0, $"{role} is granted statically: {string.Join(", ", offending)}");
        }
    }

    [Fact]
    public void AClosedPolicy_KeepsTheSelfServiceGrants()
    {
        var permissions = RolePermissionRules.Resolve([SystemRoleRules.Member], Closed());

        Assert.Contains(new PermissionModel(ResourceType.MemberAward, ResourceAction.Delete, Scope.Own), permissions);
        Assert.Contains(new PermissionModel(ResourceType.MemberAward, ResourceAction.Create, Scope.Own), permissions);
        Assert.Contains(new PermissionModel(ResourceType.BadgeProgress, ResourceAction.Create, Scope.Own), permissions);
        Assert.DoesNotContain(permissions, permission => permission.Resource == ResourceType.MemberContacts);
    }

    [Fact]
    public void TheBaselineRead_LeavesOutWhatThePolicyDecides()
    {
        var permissions = RolePermissionRules.StaticGrants([SystemRoleRules.Member]);

        foreach (var resource in new[]
                 {
                     ResourceType.MemberContacts, ResourceType.MemberBirthDate, ResourceType.MemberBirthday,
                     ResourceType.MemberAddress, ResourceType.MemberParents, ResourceType.MemberExtras,
                     ResourceType.KurinJournal
                 })
        {
            Assert.Null(RolePermissionRules.WidestScope(permissions, resource, ResourceAction.Read));
        }
    }

    [Fact]
    public void AdminGrants_CoverTheNewResources_WhateverThePolicy()
    {
        foreach (var resource in new[] { ResourceType.MemberContacts, ResourceType.MemberParents, ResourceType.KurinJournal })
        {
            foreach (var action in Enum.GetValues<ResourceAction>())
            {
                Assert.Equal(
                    Scope.KurinWide,
                    RolePermissionRules.WidestScope(RolePermissionRules.Resolve([SystemRoleRules.Admin], Closed()), resource, action));
            }
        }
    }

    [Fact]
    public void APolicy_ChangesWhatTheRolesResolveTo()
    {
        var policy = Set(
            (KurinCapability.SeeContacts, PolicyAudience.Youth, CapabilityScope.OwnGroup),
            (KurinCapability.SeeContacts, PolicyAudience.Hurtkovyy, CapabilityScope.Kurin),
            (KurinCapability.ConfirmAward1, PolicyAudience.Vykhovnyk, CapabilityScope.None),
            (KurinCapability.ConfirmAward2, PolicyAudience.Vykhovnyk, CapabilityScope.None),
            (KurinCapability.ConfirmAward3, PolicyAudience.Vykhovnyk, CapabilityScope.None),
            (KurinCapability.ConfirmAward4, PolicyAudience.Vykhovnyk, CapabilityScope.None));

        Scope? Widest(string role, ResourceType resource, ResourceAction action) =>
            RolePermissionRules.WidestScope(RolePermissionRules.Resolve([SystemRoleRules.Member, role], policy), resource, action);

        Assert.Equal(Scope.OwnGroups, Widest(SystemRoleRules.Member, ResourceType.MemberContacts, ResourceAction.Read));
        Assert.Equal(Scope.KurinWide, Widest(Hurtkovyy, ResourceType.MemberContacts, ResourceAction.Read));
        Assert.Null(Widest(Vykhovnyk, ResourceType.MemberAward, ResourceAction.Update));
        Assert.Equal(Scope.KurinWide, Widest(Zvyazkovyi, ResourceType.MemberAward, ResourceAction.Update));
    }

    [Fact]
    public void LeveledCapabilities_GrantTheirPair_AtTheWidestLevel()
    {
        var policy = Set(
            (KurinCapability.GiveWarning1, PolicyAudience.Hurtkovyy, CapabilityScope.OwnGroup),
            (KurinCapability.GiveWarning3, PolicyAudience.Hurtkovyy, CapabilityScope.Kurin));

        var grants = policy.Grants([PolicyAudience.Hurtkovyy, PolicyAudience.Youth]).ToList();

        Assert.Equal(
            new[] { new PermissionModel(ResourceType.MemberWarning, ResourceAction.Create, Scope.KurinWide) },
            grants.Where(grant => grant.Resource == ResourceType.MemberWarning));
        Assert.DoesNotContain(grants, grant => grant.Resource == ResourceType.MemberAward);
    }

    [Fact]
    public void Reach_IsTheWidestOverTheAudiencesHeld()
    {
        var policy = Set((KurinCapability.SeeAddress, PolicyAudience.Hurtkovyy, CapabilityScope.OwnGroup));

        Assert.Equal(CapabilityScope.None, policy.Reach(KurinCapability.SeeAddress, [PolicyAudience.Youth]));
        Assert.Equal(CapabilityScope.OwnGroup, policy.Reach(KurinCapability.SeeAddress, [PolicyAudience.Youth, PolicyAudience.Hurtkovyy]));
        Assert.Equal(CapabilityScope.Kurin, policy.Reach(KurinCapability.SeeAddress, [PolicyAudience.Hurtkovyy, PolicyAudience.Zvyazkovyi]));
        Assert.Equal(CapabilityScope.None, policy.Reach(KurinCapability.SeeAddress, []));
    }

    [Theory]
    [InlineData("Member", new[] { PolicyAudience.Youth })]
    [InlineData("KV.Zvyazkovyi", new[] { PolicyAudience.Zvyazkovyi, PolicyAudience.Youth })]
    [InlineData("Admin", new[] { PolicyAudience.Zvyazkovyi, PolicyAudience.Youth })]
    [InlineData("KV.Vykhovnyk", new[] { PolicyAudience.Vykhovnyk, PolicyAudience.Youth })]
    [InlineData("KV.Instruktor", new[] { PolicyAudience.Instruktor, PolicyAudience.Youth })]
    [InlineData("Kurin.Kurinnuy", new[] { PolicyAudience.Kurinnyy, PolicyAudience.Youth })]
    [InlineData("Kurin.Skarbnyk", new[] { PolicyAudience.KurinProvid, PolicyAudience.Youth })]
    [InlineData("Kurin.OtherKurin", new[] { PolicyAudience.KurinProvid, PolicyAudience.Youth })]
    [InlineData("Group.Hurtkoviy", new[] { PolicyAudience.Hurtkovyy, PolicyAudience.Youth })]
    [InlineData("Group.Pysar", new[] { PolicyAudience.GroupProvid, PolicyAudience.Youth })]
    public void PolicyAudienceRules_FoldEachOfficeIntoItsColumn(string role, PolicyAudience[] expected)
    {
        Assert.Equal(expected.Order(), PolicyAudienceRules.For([role]).Order());
    }

    [Fact]
    public void NoRoles_AreNoAudience()
    {
        Assert.Empty(PolicyAudienceRules.For([]));
        Assert.Empty(RolePermissionRules.Resolve([]));
    }

    [Fact]
    public void WriteThenRead_KeepsOnlyWhatDiffers()
    {
        var policy = Set(
            (KurinCapability.SeeContacts, PolicyAudience.Youth, CapabilityScope.None),
            (KurinCapability.SeeContacts, PolicyAudience.Vykhovnyk, CapabilityScope.Kurin),
            (KurinCapability.ReadJournal, PolicyAudience.Kurinnyy, CapabilityScope.Kurin));

        var json = policy.Write();

        Assert.Equal(
            """{"v":1,"grants":{"SeeContacts":{"Youth":"None"},"ReadJournal":{"Kurinnyy":"Kurin"}}}""",
            json);

        var read = KurinAccessPolicyModel.Read(json);
        Assert.Equal(CapabilityScope.None, read.Reach(KurinCapability.SeeContacts, PolicyAudience.Youth));
        Assert.Equal(CapabilityScope.Kurin, read.Reach(KurinCapability.ReadJournal, PolicyAudience.Kurinnyy));
        Assert.Equal(CapabilityScope.OwnGroup, read.Reach(KurinCapability.SeeContacts, PolicyAudience.Hurtkovyy));
        Assert.Equal(json, read.Write());
    }

    [Fact]
    public void TheDefaults_AreWrittenAsNothing()
    {
        Assert.Null(KurinAccessPolicyModel.Default.Write());
        Assert.True(Set((KurinCapability.SeeContacts, PolicyAudience.Youth, CapabilityScope.OwnGroup)).IsDefault);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("{}")]
    [InlineData("""{"v":1}""")]
    [InlineData("""{"v":1,"grants":[]}""")]
    public void AnEmptyDocument_IsTheDefaults(string? json)
    {
        Assert.True(KurinAccessPolicyModel.Read(json).IsDefault);
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("""{"v":2,"grants":{"SeeContacts":{"Youth":"None"}}}""")]
    [InlineData("""{"v":"1","grants":{"SeeContacts":{"Youth":"None"}}}""")]
    [InlineData("[]")]
    public void ADocumentItCannotRead_IsTheDefaults_AndSaysSo(string json)
    {
        var warnings = new List<string>();

        var policy = KurinAccessPolicyModel.Read(json, warnings.Add);

        Assert.True(policy.IsDefault);
        Assert.Single(warnings);
    }

    [Fact]
    public void Read_SkipsWhatItDoesNotKnow_AndWhatIsLocked()
    {
        const string json = """
            {
              "v": 1,
              "future": true,
              "grants": {
                "SeeFutureThing": { "Youth": "None" },
                "SeeContacts": { "Youth": "None", "Martian": "None", "Hurtkovyy": "Galaxy", "Instruktor": 2 },
                "SeeBirthDate": { "Zvyazkovyi": "None" },
                "GiveWarning1": { "Youth": "Kurin" },
                "SeeAddress": { "Hurtkovyy": "None" },
                "ReadJournal": { "Kurinnyy": "kurin" }
              }
            }
            """;
        var warnings = new List<string>();

        var policy = KurinAccessPolicyModel.Read(json, warnings.Add);

        Assert.Empty(warnings);
        Assert.Equal(new[] { KurinCapability.SeeContacts }, policy.Overrides.Keys);
        Assert.Equal(new[] { PolicyAudience.Youth }, policy.Overrides[KurinCapability.SeeContacts].Keys);
        Assert.Equal(CapabilityScope.Kurin, policy.Reach(KurinCapability.SeeBirthDate, PolicyAudience.Zvyazkovyi));
        Assert.Equal(CapabilityScope.None, policy.Reach(KurinCapability.GiveWarning1, PolicyAudience.Youth));
        Assert.Equal(CapabilityScope.None, policy.Reach(KurinCapability.ReadJournal, PolicyAudience.Kurinnyy));
    }

    [Fact]
    public void Validate_AcceptsTheFullDefaultMatrix()
    {
        var full = KurinCapabilityRules.All
            .SelectMany(descriptor => KurinCapabilityRules.Audiences
                .Select(audience => (descriptor.Key, audience, descriptor.Defaults[audience])))
            .ToArray();

        Assert.Empty(KurinAccessPolicyModel.Validate(Matrix(full)));
        Assert.True(KurinAccessPolicyModel.FromMatrix(Matrix(full)).IsDefault);
    }

    [Fact]
    public void Validate_AcceptsTheYouthColumn_OnADataRow()
    {
        Assert.Empty(KurinAccessPolicyModel.Validate(Matrix((KurinCapability.SeeBirthDate, PolicyAudience.Youth, CapabilityScope.None))));
    }

    [Fact]
    public void Validate_RefusesALockedAudience()
    {
        var errors = KurinAccessPolicyModel.Validate(Matrix((KurinCapability.SeeContacts, PolicyAudience.Zvyazkovyi, CapabilityScope.OwnGroup)));

        Assert.Single(errors);
        Assert.Throws<ArgumentException>(() =>
            KurinAccessPolicyModel.FromMatrix(Matrix((KurinCapability.SeeContacts, PolicyAudience.Zvyazkovyi, CapabilityScope.OwnGroup))));
    }

    [Fact]
    public void Validate_RefusesTheYouthColumn_OnAnActionRow()
    {
        Assert.Single(KurinAccessPolicyModel.Validate(Matrix((KurinCapability.GiveWarning1, PolicyAudience.Youth, CapabilityScope.OwnGroup))));
        Assert.Empty(KurinAccessPolicyModel.Validate(Matrix((KurinCapability.GiveWarning1, PolicyAudience.Youth, CapabilityScope.None))));
    }

    [Theory]
    [InlineData("SeeFutureThing", "Youth", "None")]
    [InlineData("seeContacts", "Youth", "None")]
    [InlineData("0", "Youth", "None")]
    [InlineData("SeeContacts", "Martian", "None")]
    [InlineData("SeeContacts", "Youth", "Galaxy")]
    [InlineData("SeeContacts", "Youth", "kurin")]
    [InlineData("SeeContacts", "Youth", "2")]
    [InlineData("SeeContacts", "Youth", null)]
    public void Validate_RefusesNamesItDoesNotKnow(string capability, string audience, string? reach)
    {
        var matrix = new Dictionary<string, IReadOnlyDictionary<string, string?>>
        {
            [capability] = new Dictionary<string, string?> { [audience] = reach }
        };

        Assert.Single(KurinAccessPolicyModel.Validate(matrix));
    }

    [Fact]
    public void EveryDefault_IsAReachItsRowOffers()
    {
        Assert.All(KurinCapabilityRules.All, descriptor =>
            Assert.All(descriptor.Defaults.Values, reach => Assert.True(descriptor.Offers(reach), $"{descriptor.Key}: {reach}")));
    }

    // The whole kurin has no гурток to bound it: «свій гурток» there would mean nobody, so it is not offered.
    [Fact]
    public void AssigningToTheWholeKurin_IsKurinOrNobody()
    {
        Assert.Equal(new[] { CapabilityScope.None, CapabilityScope.Kurin }, KurinCapabilityRules.Get(KurinCapability.AssignKurin).Reaches);
        Assert.Single(KurinAccessPolicyModel.Validate(Matrix((KurinCapability.AssignKurin, PolicyAudience.Hurtkovyy, CapabilityScope.OwnGroup))));
        Assert.Empty(KurinAccessPolicyModel.Validate(Matrix((KurinCapability.AssignKurin, PolicyAudience.Hurtkovyy, CapabilityScope.Kurin))));
        Assert.Empty(KurinAccessPolicyModel.Validate(Matrix((KurinCapability.AssignGroups, PolicyAudience.Kurinnyy, CapabilityScope.OwnGroup))));

        var read = KurinAccessPolicyModel.Read("""{"v":1,"grants":{"AssignKurin":{"Hurtkovyy":"OwnGroup"}}}""");
        Assert.True(read.IsDefault);
    }

    // Kurin · Vykhovnyk · Instruktor · Kurinnyy · KurinProvid · Hurtkovyy · GroupProvid · Youth.
    [Theory]
    [InlineData(KurinCapability.AssignKurin, "KNNKKNNN")]
    [InlineData(KurinCapability.AssignGroups, "KGGKKGGN")]
    [InlineData(KurinCapability.AssignMembers, "KGGKKGGN")]
    [InlineData(KurinCapability.AssignProvid, "KGGKKGGN")]
    public void TheAssigningRows_DefaultToWhatEachOfficeCoversItself(KurinCapability capability, string expected)
    {
        var descriptor = KurinCapabilityRules.Get(capability);

        Assert.Equal(CapabilityGroup.Agenda, descriptor.Group);
        Assert.Equal((ResourceType.AgendaItem, ResourceAction.Create), (descriptor.Resource, descriptor.Action));
        Assert.Equal(expected, string.Concat(KurinCapabilityRules.Audiences.Select(audience => descriptor.Defaults[audience] switch
        {
            CapabilityScope.Kurin => 'K',
            CapabilityScope.OwnGroup => 'G',
            _ => 'N'
        })));
    }

    // AgendaItem:Create now says only whether someone may author at all; a kurin can take it away.
    [Fact]
    public void AgendaAuthoring_ComesFromThePolicy()
    {
        var closed = Set(
            (KurinCapability.AssignGroups, PolicyAudience.Hurtkovyy, CapabilityScope.None),
            (KurinCapability.AssignMembers, PolicyAudience.Hurtkovyy, CapabilityScope.None),
            (KurinCapability.AssignProvid, PolicyAudience.Hurtkovyy, CapabilityScope.None));

        Assert.Equal(Scope.OwnGroups, RolePermissionRules.WidestScope(RolePermissionRules.Resolve([Hurtkovyy]), ResourceType.AgendaItem, ResourceAction.Create));
        Assert.Null(RolePermissionRules.WidestScope(RolePermissionRules.Resolve([Hurtkovyy], closed), ResourceType.AgendaItem, ResourceAction.Create));
        Assert.Null(RolePermissionRules.WidestScope(RolePermissionRules.Resolve([SystemRoleRules.Member]), ResourceType.AgendaItem, ResourceAction.Create));
    }
}

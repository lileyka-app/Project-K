using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Models.IdentityModule;

namespace ProjectK.Common.Rules.IdentityModule;

/// <summary>
/// The one table of what a kurin may set for itself. A configurable right is added here and
/// nowhere else: its default lives in code, so a new row needs no data migration, and
/// <see cref="RolePermissionRules"/> stops granting its pair statically on its own.
/// </summary>
public static class KurinCapabilityRules
{
    private const CapabilityScope K = CapabilityScope.Kurin;
    private const CapabilityScope G = CapabilityScope.OwnGroup;
    private const CapabilityScope N = CapabilityScope.None;

    // Declared before All: static fields initialise in textual order.
    private static readonly IReadOnlyList<CapabilityScope> AnyReach = [N, G, K];
    private static readonly IReadOnlyList<CapabilityScope> NobodyOrKurin = [N, K];

    /// <summary>Every audience, in the order the settings page shows them.</summary>
    public static readonly IReadOnlyList<PolicyAudience> Audiences = Enum.GetValues<PolicyAudience>();

    /// <summary>Every row, in the order the settings page shows them.</summary>
    public static readonly IReadOnlyList<CapabilityDescriptorModel> All =
    [
        Data(KurinCapability.SeeContacts, ResourceType.MemberContacts, K, K, K, K, K, G, G, G),
        Data(KurinCapability.SeeBirthDate, ResourceType.MemberBirthDate, K, K, K, N, N, N, N, N),
        Data(KurinCapability.SeeBirthday, ResourceType.MemberBirthday, K, K, K, K, K, K, K, K),
        Data(KurinCapability.SeeAddress, ResourceType.MemberAddress, K, G, G, N, N, N, N, N),
        Data(KurinCapability.SeeParents, ResourceType.MemberParents, K, G, G, N, N, N, N, N),
        Data(KurinCapability.SeeCardExtras, ResourceType.MemberExtras, K, G, G, N, N, N, N, N),

        Act(KurinCapability.GiveWarning1, CapabilityGroup.WarningsAwards, ResourceType.MemberWarning, ResourceAction.Create, K, G, G, N, N, N, N),
        Act(KurinCapability.GiveWarning2, CapabilityGroup.WarningsAwards, ResourceType.MemberWarning, ResourceAction.Create, K, G, G, N, N, N, N),
        Act(KurinCapability.GiveWarning3, CapabilityGroup.WarningsAwards, ResourceType.MemberWarning, ResourceAction.Create, K, G, G, N, N, N, N),
        Act(KurinCapability.CancelWarning, CapabilityGroup.WarningsAwards, ResourceType.MemberWarning, ResourceAction.Delete, K, N, N, N, N, N, N),
        Act(KurinCapability.ConfirmAward1, CapabilityGroup.WarningsAwards, ResourceType.MemberAward, ResourceAction.Update, K, G, G, N, N, N, N),
        Act(KurinCapability.ConfirmAward2, CapabilityGroup.WarningsAwards, ResourceType.MemberAward, ResourceAction.Update, K, G, G, N, N, N, N),
        Act(KurinCapability.ConfirmAward3, CapabilityGroup.WarningsAwards, ResourceType.MemberAward, ResourceAction.Update, K, G, G, N, N, N, N),
        Act(KurinCapability.ConfirmAward4, CapabilityGroup.WarningsAwards, ResourceType.MemberAward, ResourceAction.Update, K, G, G, N, N, N, N),
        Act(KurinCapability.RemoveAward, CapabilityGroup.WarningsAwards, ResourceType.MemberAward, ResourceAction.Delete, K, N, N, N, N, N, N),

        Act(KurinCapability.SignProbe, CapabilityGroup.ProbesBadges, ResourceType.ProbeProgress, ResourceAction.Update, K, G, G, N, N, N, N),
        Act(KurinCapability.UnsignProbe, CapabilityGroup.ProbesBadges, ResourceType.ProbeProgress, ResourceAction.Delete, K, G, G, N, N, N, N),
        Act(KurinCapability.ReviewBadge, CapabilityGroup.ProbesBadges, ResourceType.BadgeProgress, ResourceAction.Update, K, G, G, N, N, N, N),
        Act(KurinCapability.ChooseProbeEdition, CapabilityGroup.ProbesBadges, ResourceType.GroupProbeEdition, ResourceAction.Update, K, N, N, N, N, N, N),

        // One pair for the four: the client's AgendaItem:Create says only whether the person may
        // author at all; whom they may address is asked per target kind.
        Act(KurinCapability.AssignKurin, CapabilityGroup.Agenda, ResourceType.AgendaItem, ResourceAction.Create, K, N, N, K, K, N, N)
            with { Reaches = NobodyOrKurin },
        Act(KurinCapability.AssignGroups, CapabilityGroup.Agenda, ResourceType.AgendaItem, ResourceAction.Create, K, G, G, K, K, G, G),
        Act(KurinCapability.AssignMembers, CapabilityGroup.Agenda, ResourceType.AgendaItem, ResourceAction.Create, K, G, G, K, K, G, G),
        Act(KurinCapability.AssignProvid, CapabilityGroup.Agenda, ResourceType.AgendaItem, ResourceAction.Create, K, G, G, K, K, G, G),
        // Tags are the kurin's, with no гурток to bound them; by default whoever may address the whole kurin.
        Act(KurinCapability.AssignTags, CapabilityGroup.Agenda, ResourceType.AgendaItem, ResourceAction.Create, K, N, N, K, K, N, N)
            with { Reaches = NobodyOrKurin },

        Act(KurinCapability.ReadJournal, CapabilityGroup.Journal, ResourceType.KurinJournal, ResourceAction.Read, K, K, K, N, N, N, N),

        // Seeing tags is data, so youths may be given it: a kurin can show everyone the table with tags.
        new(KurinCapability.SeeTags, CapabilityGroup.Tags, ResourceType.MemberTag, ResourceAction.Read,
            Defaults([K, K, K, K, K, G, G, N]), YouthConfigurable: true, AnyReach),
        // Tags are the kurin's own, with no гурток to bound them: the kurin or nobody.
        Act(KurinCapability.ManageTags, CapabilityGroup.Tags, ResourceType.MemberTag, ResourceAction.Update, K, N, N, N, N, N, N)
            with { Reaches = NobodyOrKurin }
    ];

    private static readonly Dictionary<KurinCapability, CapabilityDescriptorModel> ByKey =
        All.ToDictionary(descriptor => descriptor.Key);

    private static readonly HashSet<(ResourceType, ResourceAction)> ConfigurablePairs =
        All.Select(descriptor => (descriptor.Resource, descriptor.Action)).ToHashSet();

    /// <summary>The row of a capability.</summary>
    public static CapabilityDescriptorModel Get(KurinCapability capability) => ByKey[capability];

    /// <summary>The capability of giving a пересторога of <paramref name="level"/>.</summary>
    public static KurinCapability GiveWarning(MemberWarningLevel level) => level switch
    {
        MemberWarningLevel.Level1 => KurinCapability.GiveWarning1,
        MemberWarningLevel.Level2 => KurinCapability.GiveWarning2,
        MemberWarningLevel.Level3 => KurinCapability.GiveWarning3,
        _ => throw new ArgumentOutOfRangeException(nameof(level), level, "Unknown warning level.")
    };

    /// <summary>The capability of confirming a відзначення of <paramref name="level"/>.</summary>
    public static KurinCapability ConfirmAward(MemberAwardLevel level) => level switch
    {
        MemberAwardLevel.First => KurinCapability.ConfirmAward1,
        MemberAwardLevel.Second => KurinCapability.ConfirmAward2,
        MemberAwardLevel.Third => KurinCapability.ConfirmAward3,
        MemberAwardLevel.Fourth => KurinCapability.ConfirmAward4,
        _ => throw new ArgumentOutOfRangeException(nameof(level), level, "Unknown award level.")
    };

    /// <summary>
    /// Whether (resource, action) is decided by the kurin's policy rather than by the static map.
    /// Every scope of such a pair comes from the policy, except the self-service <c>Own</c> grants.
    /// </summary>
    public static bool IsConfigurable(ResourceType resource, ResourceAction action) =>
        ConfigurablePairs.Contains((resource, action));

    private static CapabilityDescriptorModel Data(
        KurinCapability key,
        ResourceType resource,
        params CapabilityScope[] reaches) =>
        new(key, CapabilityGroup.MemberData, resource, ResourceAction.Read, Defaults(reaches), YouthConfigurable: true, AnyReach);

    // Actions never reach the youth baseline, so their Youth cell is not written out.
    private static CapabilityDescriptorModel Act(
        KurinCapability key,
        CapabilityGroup group,
        ResourceType resource,
        ResourceAction action,
        params CapabilityScope[] reaches) =>
        new(key, group, resource, action, Defaults([.. reaches, N]), YouthConfigurable: false, AnyReach);

    private static Dictionary<PolicyAudience, CapabilityScope> Defaults(CapabilityScope[] reaches)
    {
        if (reaches.Length != Audiences.Count)
        {
            throw new InvalidOperationException($"A capability needs a default for each of the {Audiences.Count} audiences.");
        }

        return Audiences.Select((audience, index) => (audience, reaches[index]))
            .ToDictionary(pair => pair.audience, pair => pair.Item2);
    }
}

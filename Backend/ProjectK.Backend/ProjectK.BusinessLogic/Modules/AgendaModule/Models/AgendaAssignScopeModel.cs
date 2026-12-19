using ProjectK.Common.Enums.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Models;

/// <summary>
/// How far the current user may assign agenda items in one kurin, as the kurin's policy says: one
/// reach per kind of target, and the гуртки an own-group reach covers. Answers the same question as
/// <see cref="Services.IAgendaAccessService.AuthorizeTargetAsync"/> for many targets at once, without a read per target.
/// </summary>
/// <param name="Kurin">The reach of <see cref="KurinCapability.AssignKurin"/>.</param>
/// <param name="Groups">The reach of <see cref="KurinCapability.AssignGroups"/>.</param>
/// <param name="Members">The reach of <see cref="KurinCapability.AssignMembers"/>.</param>
/// <param name="Provid">The reach of <see cref="KurinCapability.AssignProvid"/>.</param>
/// <param name="Tags">The reach of <see cref="KurinCapability.AssignTags"/>: the kurin or nobody.</param>
/// <param name="LedGroupKeys">The гуртки the user leads, their own member гурток included; empty unless some reach is own-group.</param>
/// <param name="UserKey">The user's account, which an own-group reach always covers.</param>
internal sealed record AgendaAssignScopeModel(
    CapabilityScope Kurin,
    CapabilityScope Groups,
    CapabilityScope Members,
    CapabilityScope Provid,
    IReadOnlySet<Guid> LedGroupKeys,
    Guid? UserKey,
    CapabilityScope Tags = CapabilityScope.None)
{
    /// <summary>Whether the user may author an item at all: some kind of target is within reach.</summary>
    public bool CanAuthor => Kurin > CapabilityScope.None || Groups > CapabilityScope.None
        || Members > CapabilityScope.None || Provid > CapabilityScope.None || Tags > CapabilityScope.None;

    /// <summary>Whether a tag may be a target: tags are the kurin's, so only a kurin-wide reach covers them.</summary>
    public bool ReachesTags => Tags == CapabilityScope.Kurin;

    /// <summary>Whether the whole kurin may be a target.</summary>
    public bool ReachesKurin => Kurin == CapabilityScope.Kurin;

    /// <summary>Whether <paramref name="groupKey"/> may be a target.</summary>
    public bool ReachesGroup(Guid groupKey) => Covers(Groups, groupKey, null);

    /// <summary>Whether a person seated in <paramref name="groupKey"/> with <paramref name="memberUserKey"/> may be a target.</summary>
    public bool ReachesMember(Guid? groupKey, Guid? memberUserKey) => Covers(Members, groupKey, memberUserKey);

    /// <summary>Whether the провід of <paramref name="groupKey"/> may be a target; null for the КВ and the курінний провід.</summary>
    public bool ReachesProvid(Guid? groupKey) => Covers(Provid, groupKey, null);

    // The same rule ResourceAccessService applies to an own-group grant: one's own record, or a
    // resource in a гурток one leads.
    private bool Covers(CapabilityScope reach, Guid? groupKey, Guid? memberUserKey) => reach switch
    {
        CapabilityScope.Kurin => true,
        CapabilityScope.OwnGroup => (memberUserKey.HasValue && memberUserKey == UserKey)
            || (groupKey.HasValue && LedGroupKeys.Contains(groupKey.Value)),
        _ => false
    };
}

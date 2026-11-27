using ProjectK.BusinessLogic.Modules.AgendaModule.Models;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.NotificationsModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.AgendaModule.Requests;
using ProjectK.Common.Entities.AgendaModule;
using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Extensions;
using ProjectK.Common.Models.AgendaModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Rules.AgendaModule;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Services;

internal interface IAgendaAccessService
{
    /// <summary>Resolves the current user's agenda context inside <paramref name="kurinKey"/>.</summary>
    Task<AgendaViewerContextModel> BuildViewerAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether the current user may assign an item to <paramref name="target"/>: the kurin's policy
    /// row for that kind of target (<see cref="KurinCapability.AssignKurin"/>, <c>AssignGroups</c>,
    /// <c>AssignMembers</c>, <c>AssignProvid</c>), checked against the target's scope by the resource
    /// guard — which also refuses a target outside the user's kurin.
    /// </summary>
    Task<ResourceAccessDecisionModel> AuthorizeTargetAsync(
        AgendaTargetRequest target,
        CancellationToken cancellationToken = default);

    /// <summary>Whether the current user may author agenda items at all: some kind of target is within reach.</summary>
    Task<bool> CanAuthorAsync(CancellationToken cancellationToken = default);

    /// <summary>The current user's assigning reach inside <paramref name="kurinKey"/>, for deciding many targets at once.</summary>
    Task<AgendaAssignScopeModel> GetAssignScopeAsync(Guid kurinKey, CancellationToken cancellationToken = default);
}

internal sealed class AgendaAccessService : IAgendaAccessService
{
    private static readonly KurinCapability[] AssignCapabilities =
    [
        KurinCapability.AssignKurin, KurinCapability.AssignGroups, KurinCapability.AssignMembers, KurinCapability.AssignProvid,
        KurinCapability.AssignTags
    ];

    private readonly ICurrentUserContext _currentUser;
    private readonly IKurinModule _kurin;
    private readonly IIdentityModule _identity;

    public AgendaAccessService(
        ICurrentUserContext currentUser,
        IUnitOfWork uow,
        IKurinModule memberships,
        IIdentityModule resourceAccess)
    {
        _currentUser = currentUser;
        _kurin = memberships;
        _identity = resourceAccess;
    }

    public async Task<AgendaViewerContextModel> BuildViewerAsync(Guid kurinKey, CancellationToken cancellationToken = default)
    {
        var userKey = _currentUser.UserId;

        // Whole-kurin leadership can manage groups anywhere; a гуртковий leader manages only its
        // groups. Both questions are asked through the same extensions every other handler uses.
        var canSeeWholeKurin = _currentUser.CanManageWholeKurin();
        var isLeadership = _currentUser.IsLeadership();

        Guid? memberKey = null;
        Guid? ownGroupKey = null;
        if (userKey.HasValue)
        {
            // The membership in this kurin, not the newest one: someone who stands in two kurins is
            // a member of both, and an item aimed at them or their гурток here must reach them here.
            var member = await _kurin.FindInKurinByAccountAsync(userKey.Value, kurinKey, cancellationToken);
            if (member is not null)
            {
                memberKey = member.MemberKey;
                ownGroupKey = member.GroupKey;
            }
        }

        // Проводи/КВ the viewer belongs to — so an item aimed at their провід is visible to them.
        var leadershipKeys = memberKey.HasValue
            ? await _kurin.GetLeadershipKeysForMemberAsync(memberKey.Value, cancellationToken)
            : (IReadOnlyList<Guid>)Array.Empty<Guid>();

        // The tags the viewer carries in this kurin: an item aimed at a tag reaches whoever has it now.
        var tagKeys = memberKey.HasValue
            ? await _kurin.GetTagKeysOfMemberAsync(kurinKey, memberKey.Value, cancellationToken)
            : [];

        var visibilityGroups = new HashSet<Guid>();
        if (ownGroupKey.HasValue)
        {
            visibilityGroups.Add(ownGroupKey.Value);
        }

        // A гуртковий answers for tasks set to their гурток even where their office grants no right to
        // manage it (a youth гуртковий of УПЮ), so any group office counts here, not only leadership.
        var holdsGroupOffice = (_currentUser.Roles ?? Array.Empty<string>()).Any(SystemRoleRules.IsGroupOffice);
        IReadOnlyCollection<Guid> ledGroups = Array.Empty<Guid>();
        if ((isLeadership || holdsGroupOffice) && !canSeeWholeKurin && userKey.HasValue)
        {
            ledGroups = await _identity.GetLedGroupKeysAsync(userKey.Value, kurinKey, cancellationToken);
            foreach (var groupKey in ledGroups)
            {
                visibilityGroups.Add(groupKey);
            }
        }

        return new AgendaViewerContextModel(
            KurinKey: kurinKey,
            ViewerUserKey: userKey,
            ViewerMemberKey: memberKey,
            ViewerOwnGroupKey: ownGroupKey,
            VisibilityGroupKeys: visibilityGroups,
            ViewerLeadershipKeys: leadershipKeys,
            CanSeeWholeKurin: canSeeWholeKurin,
            IsLeadership: isLeadership,
            LedGroupKeysOrNull: ledGroups,
            ViewerTagKeysOrNull: tagKeys,
            TagCarriersReach: await _kurin.GetCarrierScopeAsync(kurinKey, cancellationToken));
    }

    public async Task<ResourceAccessDecisionModel> AuthorizeTargetAsync(
        AgendaTargetRequest target,
        CancellationToken cancellationToken = default)
    {
        // A kurin with tags off takes no new tag targets; those it already has stay (only new ones come here).
        if (target.TargetType == AgendaTargetType.Tag
            && (_currentUser.KurinKey is not { } kurinKey || !await _kurin.IsEnabledAsync(kurinKey, cancellationToken)))
        {
            return ResourceAccessDecisionModel.Deny("The kurin has tags turned off.");
        }

        (KurinCapability Capability, ResourceType Scope)? right = target.TargetType switch
        {
            AgendaTargetType.Kurin => (KurinCapability.AssignKurin, ResourceType.Kurin),
            AgendaTargetType.Group => (KurinCapability.AssignGroups, ResourceType.Group),
            AgendaTargetType.Member => (KurinCapability.AssignMembers, ResourceType.Member),
            AgendaTargetType.Leadership => (KurinCapability.AssignProvid, ResourceType.Leadership),
            AgendaTargetType.Tag => (KurinCapability.AssignTags, ResourceType.MemberTag),
            _ => null
        };

        // A провід's scope is its гурток's, or the kurin alone for the КВ and the курінний провід —
        // so an own-group reach covers the провід of a гурток one leads and never a kurin-level one.
        return right is { } known
            ? await _identity.CheckCapabilityAsync(known.Capability, known.Scope, target.TargetKey, cancellationToken)
            : ResourceAccessDecisionModel.Deny($"Unknown target type {target.TargetType}.");
    }

    public async Task<bool> CanAuthorAsync(CancellationToken cancellationToken = default)
    {
        foreach (var capability in AssignCapabilities)
        {
            if (await _identity.GetCapabilityScopeAsync(capability, cancellationToken) > CapabilityScope.None)
            {
                return true;
            }
        }

        return false;
    }

    public async Task<AgendaAssignScopeModel> GetAssignScopeAsync(Guid kurinKey, CancellationToken cancellationToken = default)
    {
        var kurin = await _identity.GetCapabilityScopeAsync(KurinCapability.AssignKurin, cancellationToken);
        var groups = await _identity.GetCapabilityScopeAsync(KurinCapability.AssignGroups, cancellationToken);
        var members = await _identity.GetCapabilityScopeAsync(KurinCapability.AssignMembers, cancellationToken);
        var provid = await _identity.GetCapabilityScopeAsync(KurinCapability.AssignProvid, cancellationToken);
        var tags = await _identity.GetCapabilityScopeAsync(KurinCapability.AssignTags, cancellationToken);

        var userKey = _currentUser.UserId;
        IReadOnlySet<Guid> ledGroups = new HashSet<Guid>();
        if (userKey.HasValue && new[] { kurin, groups, members, provid }.Contains(CapabilityScope.OwnGroup))
        {
            ledGroups = (await _identity.GetLedGroupKeysAsync(userKey.Value, kurinKey, cancellationToken)).ToHashSet();
        }

        return new AgendaAssignScopeModel(kurin, groups, members, provid, ledGroups, userKey, tags);
    }

    /// <summary>
    /// Creator or leadership may edit/delete an item. This and the check below are pure functions
    /// over an already-loaded item, shared by the update, delete and status handlers, so no extra
    /// queries run; whether a viewer may move a task is <see cref="AgendaCompletionRules.CanChangeStatus"/>.
    /// </summary>
    public static bool CanManage(AgendaItem item, AgendaViewerContextModel viewer)
    {
        if (viewer.CanSeeWholeKurin)
        {
            return true;
        }

        if (viewer.ViewerUserKey.HasValue && item.CreatedByUserKey == viewer.ViewerUserKey.Value)
        {
            return true;
        }

        if (viewer.IsLeadership)
        {
            return item.Assignments.Any(a =>
                a.TargetType == AgendaTargetType.Group && viewer.VisibilityGroupKeys.Contains(a.TargetKey));
        }

        return false;
    }

    /// <summary>
    /// Whether the item is visible to the viewer — mirrors the repository's feed filter so an RSVP is
    /// only accepted on events the user could actually see. Requires <see cref="AgendaItem.Assignments"/>.
    /// </summary>
    public static bool IsVisibleTo(AgendaItem item, AgendaViewerContextModel viewer)
        => AgendaVisibilityRules.IsVisible(item, viewer.ToScope());
}

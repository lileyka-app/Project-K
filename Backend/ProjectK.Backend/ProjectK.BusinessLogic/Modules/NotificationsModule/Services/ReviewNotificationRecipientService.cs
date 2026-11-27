using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.NotificationsModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.NotificationsModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Rules.IdentityModule;
using ProjectK.Common.Rules.KurinModule;
using ProjectK.Common.Rules.MemberModule;

namespace ProjectK.BusinessLogic.Modules.NotificationsModule.Services;

/// <summary>Who is told that something in a kurin waits on a reviewer.</summary>
internal interface IReviewNotificationRecipientService
{
    /// <summary>
    /// The accounts that may act on <paramref name="subject"/> for a member of
    /// <paramref name="groupKey"/> in <paramref name="kurinKey"/>, without
    /// <paramref name="excludedUserKey"/> (the one who caused it).
    /// </summary>
    Task<IReadOnlyCollection<Guid>> ResolveAsync(
        ReviewSubject subject,
        Guid kurinKey,
        Guid? groupKey,
        Guid? excludedUserKey,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Tells exactly the people who could act: every office holder in the kurin whose reach covers the
/// member's гурток. For awards and badges that reach is the kurin's policy — a kurin that took
/// confirming away from впорядники stops notifying them too; for a profile it is the static
/// <c>Member:Update</c>. Derived, never listed, because a hardcoded list here kept notifying
/// Курінний and Гуртковий after the офіс model took their member rights away.
/// </summary>
internal sealed class ReviewNotificationRecipientService : IReviewNotificationRecipientService
{
    private static readonly KurinCapability[] AwardCapabilities =
    [
        KurinCapability.ConfirmAward1, KurinCapability.ConfirmAward2,
        KurinCapability.ConfirmAward3, KurinCapability.ConfirmAward4
    ];

    private readonly IUnitOfWork _unitOfWork;
    private readonly IKurinModule _kurin;
    private readonly IIdentityModule _identity;

    public ReviewNotificationRecipientService(
        IUnitOfWork unitOfWork,
        IKurinModule memberships,
        IIdentityModule policies)
    {
        _unitOfWork = unitOfWork;
        _kurin = memberships;
        _identity = policies;
    }

    public async Task<IReadOnlyCollection<Guid>> ResolveAsync(
        ReviewSubject subject,
        Guid kurinKey,
        Guid? groupKey,
        Guid? excludedUserKey,
        CancellationToken cancellationToken = default)
    {
        var policy = await _identity.GetAsync(kurinKey, cancellationToken);
        var reviewers = new HashSet<Guid>();

        await AddKurinOfficeHoldersAsync(reviewers, subject, policy, kurinKey, groupKey, cancellationToken);
        await AddGroupOfficeHoldersAsync(reviewers, subject, policy, kurinKey, groupKey, cancellationToken);

        if (excludedUserKey.HasValue)
        {
            reviewers.Remove(excludedUserKey.Value);
        }

        return reviewers.ToList();
    }

    /// <summary>
    /// The КВ and the курінний провід: everyone whose office reaches the whole kurin, and those
    /// reaching their own гуртки when they lead this one — which, for an office outside a гурток,
    /// is a mentor assignment.
    /// </summary>
    private async Task AddKurinOfficeHoldersAsync(
        HashSet<Guid> reviewers,
        ReviewSubject subject,
        KurinAccessPolicyModel policy,
        Guid kurinKey,
        Guid? groupKey,
        CancellationToken cancellationToken)
    {
        var kv = MentorOfficeRules.KvWithMentors(
            await _unitOfWork.Leaderships.GetOfficeHoldersAsync(kurinKey, LeadershipType.KV, cancellationToken),
            await _unitOfWork.MentorAssignments.GetActiveMentorsInKurinAsync(kurinKey, cancellationToken));
        var holders = kv
            .Concat(await _unitOfWork.Leaderships.GetOfficeHoldersAsync(kurinKey, LeadershipType.Kurin, cancellationToken))
            .Where(holder => holder.UserKey.HasValue && holder.Office is not null)
            .Select(holder => (UserKey: holder.UserKey!.Value, Reach: ReachOf(subject, policy, SystemRoleRules.ForOffice(holder.Office!.Type, holder.Office.Role))))
            .ToList();

        reviewers.UnionWith(holders.Where(holder => holder.Reach == CapabilityScope.Kurin).Select(holder => holder.UserKey));

        var groupReach = holders.Where(holder => holder.Reach == CapabilityScope.OwnGroup).Select(holder => holder.UserKey).ToHashSet();
        if (groupKey is null || groupReach.Count == 0)
        {
            return;
        }

        var mentors = await _unitOfWork.MentorAssignments.GetByGroupKeyAsync(groupKey.Value, cancellationToken);
        reviewers.UnionWith(mentors
            .Where(assignment => assignment.RevokedAtUtc is null && groupReach.Contains(assignment.MentorUserKey))
            .Select(assignment => assignment.MentorUserKey));
    }

    /// <summary>
    /// Гуртковий проводи: of this гурток when their office reaches their own, of every гурток when a
    /// kurin has stretched it to the whole kurin.
    /// </summary>
    private async Task AddGroupOfficeHoldersAsync(
        HashSet<Guid> reviewers,
        ReviewSubject subject,
        KurinAccessPolicyModel policy,
        Guid kurinKey,
        Guid? groupKey,
        CancellationToken cancellationToken)
    {
        var offices = LeadershipOfficeRules.Grouping[LeadershipType.Group]
            .Select(office => (Office: office, Reach: ReachOf(subject, policy, SystemRoleRules.ForOffice(LeadershipType.Group, office))))
            .ToList();
        var wholeKurin = offices.Where(o => o.Reach == CapabilityScope.Kurin).Select(o => o.Office).ToList();
        var ownGroup = offices.Where(o => o.Reach == CapabilityScope.OwnGroup).Select(o => o.Office).ToList();

        var memberKeys = new List<Guid>();
        if (wholeKurin.Count > 0)
        {
            foreach (var group in await _unitOfWork.Groups.GetAllAsync(kurinKey, cancellationToken))
            {
                memberKeys.AddRange(await _unitOfWork.Leaderships.GetActiveOfficeMemberKeysAsync(
                    wholeKurin, groupKey: group.GroupKey, cancellationToken: cancellationToken));
            }
        }

        if (groupKey.HasValue && ownGroup.Count > 0)
        {
            memberKeys.AddRange(await _unitOfWork.Leaderships.GetActiveOfficeMemberKeysAsync(
                ownGroup, groupKey: groupKey, cancellationToken: cancellationToken));
        }

        if (memberKeys.Count == 0)
        {
            return;
        }

        var memberToUser = (await _kurin.GetLookupByKurinAsync(kurinKey, cancellationToken))
            .Where(candidate => candidate.UserKey.HasValue)
            .GroupBy(candidate => candidate.MemberKey)
            .ToDictionary(group => group.Key, group => group.First().UserKey!.Value);

        reviewers.UnionWith(memberKeys.Where(memberToUser.ContainsKey).Select(memberKey => memberToUser[memberKey]));
    }

    private static CapabilityScope ReachOf(ReviewSubject subject, KurinAccessPolicyModel policy, string role)
    {
        if (subject == ReviewSubject.Profile)
        {
            return RolePermissionRules.WidestScope(RolePermissionRules.StaticGrants([role]), ResourceType.Member, ResourceAction.Update) switch
            {
                Scope.KurinWide => CapabilityScope.Kurin,
                Scope.OwnGroups => CapabilityScope.OwnGroup,
                _ => CapabilityScope.None
            };
        }

        var audiences = PolicyAudienceRules.For([role]);
        return subject == ReviewSubject.Award
            ? AwardCapabilities.Max(capability => policy.Reach(capability, audiences))
            : policy.Reach(KurinCapability.ReviewBadge, audiences);
    }
}

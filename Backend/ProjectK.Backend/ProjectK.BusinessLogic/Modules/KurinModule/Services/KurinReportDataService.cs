using Microsoft.Extensions.Configuration;
using ProjectK.BusinessLogic.Modules.KurinModule.Models;
using ProjectK.BusinessLogic.Modules.KurinModule.Rules;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Models.ProbesAndBadgesModule;
using ProjectK.Common.Rules.KurinModule;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Services;

/// <summary>
/// Gathers the звіт куреня: the kurin, its гуртки and each person with their way, progress and roles,
/// split into кадра and youth. Who stands where comes from <see cref="KurinReportRosterRules"/>, the
/// header — when, by whom, the release — and the tags the reader may see.
/// </summary>
internal sealed class KurinReportDataService
{
    private readonly IKurinReportRepository _source;
    private readonly ICurrentUserContext _currentUser;
    private readonly IBlobReadLinkService _links;
    private readonly IKurinReportMediaService _media;
    private readonly IProbesAndBadgesModule _probesAndBadges;
    private readonly IAwardsCatalogService _honours;
    private readonly IConfiguration _configuration;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IKurinTagVisibilityService _tags;

    public KurinReportDataService(
        ICurrentUserContext currentUser,
        IBlobReadLinkService links,
        IKurinReportMediaService media,
        IProbesAndBadgesModule probesAndBadges,
        IUnitOfWork unitOfWork,
        IAwardsCatalogService honours,
        IConfiguration configuration,
        IKurinTagVisibilityService tags)
    {
        _honours = honours;
        _source = unitOfWork.KurinReports;
        _currentUser = currentUser;
        _links = links;
        _media = media;
        _probesAndBadges = probesAndBadges;
        _configuration = configuration;
        _unitOfWork = unitOfWork;
        _tags = tags;
    }

    public async Task<KurinReportDataModel?> BuildAsync(Guid kurinKey, CancellationToken cancellationToken)
    {
        var source = await _source.LoadAsync(kurinKey, _currentUser.UserId, cancellationToken);
        if (source is null)
        {
            return null;
        }

        var (kurin, groups, mentorAssignments, members, usersByKey, _) = source;
        var progressByMember = await _probesAndBadges.GetDetailsForMembersAsync(
            members.Select(member => member.MemberKey).ToArray(),
            cancellationToken);

        var groupNamesByKey = groups.ToDictionary(group => group.GroupKey, group => group.Name);
        var memberByUserKey = members
            .Where(member => member.UserKey.HasValue)
            .GroupBy(member => member.UserKey!.Value)
            .ToDictionary(group => group.Key, group => group.First());
        var mentoredGroupsByUserKey = KurinReportRosterRules.MentoredGroupsByUser(mentorAssignments, groupNamesByKey);
        var tags = await ReadTagsAsync(kurinKey, source, cancellationToken);

        // A senior kurin's own names for its roles, as its screens show them: its Писар is its «Скриптор» here too.
        var roleNames = KurinRoleRules.Read(kurin.RoleNames);
        var reportMembers = new List<KurinReportMemberModel>(members.Count);
        foreach (var member in members)
        {
            reportMembers.Add(await BuildMemberReportAsync(
                member,
                source,
                progressByMember.GetValueOrDefault(member.MemberKey) ?? MemberProgressDetailModel.Empty,
                kurinKey,
                groupNamesByKey,
                mentoredGroupsByUserKey,
                tags.Of(member),
                roleNames,
                cancellationToken));
        }

        var reportGroups = new List<KurinReportGroupModel>(groups.Count);
        foreach (var group in groups)
        {
            reportGroups.Add(new KurinReportGroupModel(
                group.GroupKey,
                group.Name,
                group.Description,
                _links.For(group.SilhouetteBlobName),
                await _media.TryDownloadAsync(group.SilhouetteBlobName, cancellationToken),
                KurinReportRosterRules.MentorNames(group.GroupKey, mentorAssignments, memberByUserKey, usersByKey),
                members
                    .Where(member => KurinReportRosterRules.GroupOf(source, member.MemberKey) == group.GroupKey)
                    .OrderBy(member => member.LastName)
                    .ThenBy(member => member.FirstName)
                    .Select(member => new KurinReportGroupMemberModel(
                        member.MemberKey,
                        NameRules.Full(member.FirstName, member.MiddleName, member.LastName),
                        member.Email,
                        member.PhoneNumber,
                        KurinReportRosterRules.LatestLevelOf(member),
                        member.IsPlastunka))
                    .ToArray()));
        }

        // A senior kurin has no кадра виховників: its Звʼязковий and курінний are its члени like everyone else.
        var staffKeys = KurinUladRules.IsSenior(kurin.Branch)
            ? []
            : KurinReportRosterRules.StaffKeys(members, mentorAssignments, groups, kurinKey);

        var staff = reportMembers
            .Where(member => staffKeys.Contains(member.MemberKey))
            .OrderBy(member => member.FullName, StringComparer.CurrentCulture)
            .ToArray();

        var youth = reportMembers
            .Where(member => !staffKeys.Contains(member.MemberKey))
            .OrderBy(member => member.FullName, StringComparer.CurrentCulture)
            .ToArray();

        return new KurinReportDataModel(
            ReadHeader(usersByKey),
            new KurinReportKurinModel(
                kurin.KurinKey,
                kurin.Number,
                kurin.Stanytsia,
                kurin.RegionOrCountry,
                kurin.NamedAfter,
                kurin.Description,
                KurinUladRules.IsSenior(kurin.Branch) ? KurinUladRules.DescribeSenior(kurin.Numbering()) : null),
            reportGroups,
            staff,
            youth,
            KurinReportRosterRules.LevelTally(
                kurin.Branch,
                reportMembers.Where(member => PlastLevelRules.CountsAsYouth(staffKeys.Contains(member.MemberKey), member.LatestPlastLevel)).ToArray()),
            reportMembers,
            tags.Shown);
    }

    private async Task<KurinReportMemberModel> BuildMemberReportAsync(
        KurinReportSourceMemberModel member,
        KurinReportSourceDataModel source,
        MemberProgressDetailModel progress,
        Guid kurinKey,
        IReadOnlyDictionary<Guid, string> groupNamesByKey,
        IReadOnlyDictionary<Guid, IReadOnlyList<string>> mentoredGroupsByUserKey,
        IReadOnlyList<string> tagNames,
        IReadOnlyDictionary<OfficeRole, string> roleNames,
        CancellationToken cancellationToken)
    {
        return new KurinReportMemberModel(
            member.MemberKey,
            member.UserKey,
            KurinReportRosterRules.GroupOf(source, member.MemberKey),
            KurinReportRosterRules.GroupOf(source, member.MemberKey) is Guid groupKey && groupNamesByKey.TryGetValue(groupKey, out var groupName)
                ? groupName
                : null,
            NameRules.Full(member.FirstName, member.MiddleName, member.LastName),
            KurinReportRosterRules.Initials(member),
            member.Email,
            member.PhoneNumber,
            member.DateOfBirth,
            member.Address,
            member.School,
            _links.For(member.ProfilePhotoBlobName),
            await _media.TryDownloadAsync(member.ProfilePhotoBlobName, cancellationToken),
            KurinReportRosterRules.LatestLevelOf(member),
            member.UserKey is Guid mentorUserKey
                && mentoredGroupsByUserKey.TryGetValue(mentorUserKey, out var mentoredGroups)
                ? mentoredGroups
                : [],
            member.Levels
                .OrderByDescending(item => item.DateAchieved)
                .Select(item => new KurinReportPlastLevelModel(item.PlastLevel, item.DateAchieved))
                .ToArray(),
            progress.Probes
                .OrderBy(item => item.ProbeId)
                .Select(item =>
                {
                    var probe = _probesAndBadges.GetGroupedProbeById(item.ProbeId);
                    return new KurinReportProbeModel(
                        item.ProbeId,
                        KurinReportRosterRules.ProbeTitle(item.ProbeId, probe),
                        item.Status,
                        KurinReportRules.ProbeStatus(item.Status),
                        item.CompletedAtUtc,
                        item.CompletedByName,
                        item.VerifiedAtUtc,
                        item.VerifiedByName);
                })
                .ToArray(),
            progress.ConfirmedBadges
                .OrderBy(item => item.BadgeId)
                .Select(item =>
                {
                    var badge = _probesAndBadges.GetBadgeById(item.BadgeId);
                    return new KurinReportBadgeModel(
                        item.BadgeId,
                        badge?.Title ?? item.BadgeId,
                        item.Status,
                        KurinReportRules.BadgeStatus(item.Status),
                        item.ReviewedAtUtc,
                        item.ReviewedByName,
                        item.ReviewedByRole);
                })
                .ToArray(),
            member.Warnings
                .Where(item => item.RevokedAtUtc == null && item.ExpiresAtUtc >= DateTime.UtcNow)
                .OrderByDescending(item => item.IssuedAtUtc)
                .Select(item => new KurinReportWarningModel(
                    item.Level,
                    KurinReportRules.WarningLevel(item.Level),
                    item.IssuedAtUtc,
                    item.ExpiresAtUtc,
                    item.RevokedAtUtc.HasValue))
                .ToArray(),
            member.Awards
                .OrderByDescending(item => item.DateAcquired)
                .Select(item => new KurinReportAwardModel(
                    item.Level,
                    KurinReportRules.Award(item.Level, item.CatalogId, id => _honours.GetById(id)?.Title),
                    item.DateAcquired,
                    item.Note,
                    item.Status,
                    KurinReportRules.BadgeStatus(item.Status)))
                .ToArray(),
            member.Offices
                .Where(item => KurinReportRosterRules.BelongsToKurin(item, kurinKey, groupNamesByKey))
                .OrderByDescending(item => item.StartDate)
                .Select(item => new KurinReportOfficeModel(
                    item.Type,
                    KurinReportRules.LeadershipType(item.Type),
                    item.Role,
                    KurinRoleRules.Label(item.Role, roleNames, member.IsPlastunka),
                    KurinReportRosterRules.LeadershipScopeName(item, groupNamesByKey),
                    item.StartDate,
                    item.EndDate))
                .ToArray(),
            tagNames,
            member.IsPlastunka);
    }

    /// <summary>The header for a report made now by the current user, named from <paramref name="usersByKey"/>.</summary>
    public KurinReportHeaderModel ReadHeader(IReadOnlyDictionary<Guid, AppUser> usersByKey)
        => new(
            DateTime.UtcNow,
            ResolveCurrentUserName(usersByKey),
            ResolveCurrentUserEmail(usersByKey),
            ResolveReleaseInfo("Version"),
            // Not through ResolveReleaseInfo: its "unknown" fallback would print as a code name.
            ReleaseDisplayRules.CodeName(_configuration["ReleaseInfo:Codename"] ?? _configuration["ReleaseInfo:CodeName"]));

    private string ResolveCurrentUserName(IReadOnlyDictionary<Guid, AppUser> usersByKey)
    {
        if (_currentUser.UserId is Guid userKey && usersByKey.TryGetValue(userKey, out var user))
        {
            var fullName = NameRules.FirstLast(user.FirstName, user.LastName);
            return string.IsNullOrWhiteSpace(fullName) ? user.Email ?? user.UserName ?? user.Id.ToString() : fullName;
        }

        return "Unknown user";
    }

    private string? ResolveCurrentUserEmail(IReadOnlyDictionary<Guid, AppUser> usersByKey)
    {
        return _currentUser.UserId is Guid userKey && usersByKey.TryGetValue(userKey, out var user)
            ? user.Email
            : null;
    }

    private string ResolveReleaseInfo(params string[] keys)
    {
        foreach (var key in keys)
        {
            var value = _configuration[$"ReleaseInfo:{key}"];
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return "unknown";
    }

    /// <summary>The tags of the people in <paramref name="source"/>, read only when the reader sees some.</summary>
    public async Task<KurinReportTagsModel> ReadTagsAsync(Guid kurinKey, KurinReportSourceDataModel source, CancellationToken cancellationToken)
    {
        var showsTagsOf = await _tags.ShowsTagsOfAsync(kurinKey, cancellationToken);
        var tagsShown = source.Members.Any(member => showsTagsOf(member.UserKey, KurinReportRosterRules.GroupOf(source, member.MemberKey)));
        var tagNamesByMember = tagsShown ? await TagNamesByMemberAsync(kurinKey, cancellationToken) : new Dictionary<Guid, IReadOnlyList<string>>();

        return new KurinReportTagsModel(
            tagsShown,
            member => showsTagsOf(member.UserKey, KurinReportRosterRules.GroupOf(source, member.MemberKey))
                ? tagNamesByMember.GetValueOrDefault(member.MemberKey) ?? []
                : []);
    }

    // Every person's tags in the kurin by name, in one read of the tags and one of who carries them.
    private async Task<Dictionary<Guid, IReadOnlyList<string>>> TagNamesByMemberAsync(Guid kurinKey, CancellationToken cancellationToken)
    {
        var names = (await _unitOfWork.KurinTags.GetForKurinAsync(kurinKey, cancellationToken))
            .ToDictionary(tag => tag.KurinTagKey, tag => tag.Name);
        return (await _unitOfWork.KurinTags.GetAssignmentsAsync(kurinKey, cancellationToken))
            .Where(assignment => names.ContainsKey(assignment.KurinTagKey))
            .GroupBy(assignment => assignment.MemberKey)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<string>)group.Select(assignment => names[assignment.KurinTagKey])
                    .Order(StringComparer.CurrentCulture)
                    .ToArray());
    }
}

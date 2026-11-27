using Microsoft.AspNetCore.Identity;
using ProjectK.BusinessLogic.Modules.AgendaModule.Models;
using ProjectK.BusinessLogic.Modules.AgendaModule.Rules;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.AgendaModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Extensions;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Rules.MemberModule;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Services;

/// <summary>
/// Every name the agenda shows or records: the labels a page of items needs for its assignments and
/// creators, the names a task's targets need for the journal, and the authors who have no member
/// record in the kurin. Only the people the items name are read, never the whole kurin.
/// </summary>
internal sealed class AgendaNameService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IKurinModule _kurin;
    private readonly UserManager<AppUser> _userManager;

    public AgendaNameService(IUnitOfWork unitOfWork, IKurinModule kurin, UserManager<AppUser> userManager)
    {
        _unitOfWork = unitOfWork;
        _kurin = kurin;
        _userManager = userManager;
    }

    /// <summary>The names a page of <paramref name="items"/> labels its assignments and creators with.</summary>
    public async Task<AgendaLabelsModel> LoadAsync(Guid kurinKey, IEnumerable<AgendaItem> items, CancellationToken cancellationToken)
    {
        var groupNames = await _kurin.GetGroupNamesAsync(kurinKey, cancellationToken);
        var members = await _kurin.ReadMembersAsync(kurinKey, AgendaMemberSelectionRules.ToLabel(items), cancellationToken);
        var memberNames = members.ToDictionary(m => m.MemberKey, m => m.Person.FullName);
        // Creators are app users; resolve their display name through the linked member record.
        var creatorNames = AgendaCreatorRules.FromMembers(members.Select(m => m.Person));
        var leadershipRefs = await _kurin.GetLeadershipsInKurinAsync(kurinKey, cancellationToken);

        // Проводи and tags are named by the kurin, not by a person or a гурток; one table labels both.
        var targetLabels = leadershipRefs.ToDictionary(
            r => r.LeadershipKey,
            r => AgendaNameRules.LabelFor(r.Type, r.GroupKey, groupNames));
        foreach (var tag in await _kurin.GetTagsAsync(kurinKey, cancellationToken))
        {
            targetLabels[tag.KurinTagKey] = AgendaNameRules.TagLabel(tag.Name);
        }

        // Include archived groups so historical items still resolve their colour/icon.
        var categories = (await _unitOfWork.AgendaCategories.GetForKurinAsync(kurinKey, includeArchived: true, cancellationToken))
            .ToDictionary(c => c.AgendaCategoryKey);
        var memberGroups = members.GroupBy(m => m.MemberKey).ToDictionary(g => g.Key, g => g.First().GroupKey);

        return new AgendaLabelsModel(groupNames, memberNames, creatorNames, targetLabels, categories, memberGroups);
    }

    /// <summary>
    /// The names <paramref name="targets"/> need for the kurin's journal, all at once: no гуртки for a task
    /// aimed at people, nobody for one aimed at the kurin.
    /// </summary>
    public async Task<AgendaTargetLabelsModel> LoadAsync(
        Guid kurinKey,
        IEnumerable<(AgendaTargetType Type, Guid Key)> targets,
        CancellationToken cancellationToken)
    {
        var list = targets.ToList();

        IReadOnlyDictionary<Guid, string> groups = new Dictionary<Guid, string>();
        if (list.Any(target => target.Type is AgendaTargetType.Group or AgendaTargetType.Leadership))
        {
            groups = await _kurin.GetGroupNamesAsync(kurinKey, cancellationToken);
        }

        IReadOnlyDictionary<Guid, string> members = new Dictionary<Guid, string>();
        var memberKeys = list.Where(target => target.Type == AgendaTargetType.Member).Select(target => target.Key).Distinct().ToList();
        if (memberKeys.Count > 0)
        {
            members = MemberNameRules.ByMember((
                await _kurin.GetMembersInKurinAsync(kurinKey, new MemberSelectionModel(memberKeys, [], []), cancellationToken)).Select(person => person.Person));
        }

        IReadOnlyDictionary<Guid, string> leaderships = new Dictionary<Guid, string>();
        if (list.Any(target => target.Type == AgendaTargetType.Leadership))
        {
            leaderships = (await _kurin.GetLeadershipsInKurinAsync(kurinKey, cancellationToken))
                .ToDictionary(found => found.LeadershipKey, found => AgendaNameRules.LabelFor(found.Type, found.GroupKey, groups));
        }

        IReadOnlyDictionary<Guid, string> tags = new Dictionary<Guid, string>();
        if (list.Any(target => target.Type == AgendaTargetType.Tag))
        {
            tags = (await _kurin.GetTagsAsync(kurinKey, cancellationToken))
                .ToDictionary(tag => tag.KurinTagKey, tag => AgendaNameRules.TagLabel(tag.Name));
        }

        return new AgendaTargetLabelsModel(groups, members, leaderships, tags);
    }

    /// <summary>
    /// The names the members gave, filled in with the accounts that have no member record here — an
    /// administrator, say — so authorship still shows.
    /// </summary>
    public async Task<IReadOnlyDictionary<Guid, string>> ResolveAsync(
        IReadOnlyDictionary<Guid, string> fromMembers,
        IEnumerable<AgendaItem> items,
        CancellationToken cancellationToken)
    {
        var names = new Dictionary<Guid, string>(fromMembers);
        foreach (var key in AgendaCreatorRules.AccountsNamedBy(items).Where(key => !names.ContainsKey(key)))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var user = await _userManager.FindByIdAsync(key.ToString());
            if (user is null)
            {
                continue;
            }

            var fullName = NameRules.FirstLast(user.FirstName, user.LastName);
            names[key] = string.IsNullOrWhiteSpace(fullName) ? (user.Email ?? "—") : fullName;
        }

        return names;
    }
}

using ProjectK.BusinessLogic.Modules.AgendaModule.Models;
using ProjectK.BusinessLogic.Modules.AgendaModule.Rules;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Rules.MemberModule;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Services;

/// <summary>
/// Reads the names the targets of a task or event need, for the kurin's journal. Only what the
/// targets need is read: no гуртки for a task aimed at people, nobody for one aimed at the kurin.
/// </summary>
internal sealed class AgendaTargetNameService
{
    private readonly IKurinModule _kurin;

    public AgendaTargetNameService(IKurinModule memberships)
    {
        _kurin = memberships;
    }

    /// <summary>Reads the names <paramref name="targets"/> need, all of them at once.</summary>
    public async Task<AgendaTargetNamesModel> LoadAsync(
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
            members = MemberSummaryRules.ByMember((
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

        return new AgendaTargetNamesModel(groups, members, leaderships, tags);
    }
}

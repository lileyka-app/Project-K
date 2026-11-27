using ProjectK.BusinessLogic.Modules.AgendaModule.Rules;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Entities.AgendaModule;
using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Extensions;
using ProjectK.Common.Models.AgendaModule;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Services;

/// <summary>Reads the <see cref="AgendaRosterModel"/> a page of items needs, and nobody it does not.</summary>
internal sealed class AgendaRosterService
{
    private readonly IMembershipDirectory _memberships;
    private readonly IOfficeDirectory _offices;
    private readonly IKurinTagDirectory _tags;

    public AgendaRosterService(IMembershipDirectory memberships, IOfficeDirectory offices, IKurinTagDirectory tags)
    {
        _memberships = memberships;
        _offices = offices;
        _tags = tags;
    }

    /// <summary>Reads the people the items stand for and the holders of every провід they aim at.</summary>
    public async Task<AgendaRosterModel> LoadAsync(Guid kurinKey, IEnumerable<AgendaItem> items, CancellationToken cancellationToken)
    {
        var list = items as IReadOnlyCollection<AgendaItem> ?? items.ToList();
        var members = await _memberships.ReadMembersAsync(kurinKey, AgendaMemberSelectionRules.ToLabel(list), cancellationToken);
        return await LoadAsync(members.GroupBy(m => m.MemberKey).ToDictionary(g => g.Key, g => g.First().GroupKey), list, cancellationToken);
    }

    /// <summary>The same, over a kurin's members already read for the page.</summary>
    public async Task<AgendaRosterModel> LoadAsync(
        IReadOnlyDictionary<Guid, Guid?> memberGroups,
        IEnumerable<AgendaItem> items,
        CancellationToken cancellationToken)
    {
        var leadershipKeys = items
            .SelectMany(item => item.Assignments)
            .Where(a => a.TargetType == AgendaTargetType.Leadership && a.CompletionMode == AgendaCompletionMode.PerMember)
            .Select(a => a.TargetKey)
            .Distinct()
            .ToList();

        IReadOnlyDictionary<Guid, IReadOnlyList<Guid>> leadershipMembers = leadershipKeys.Count == 0
            ? new Dictionary<Guid, IReadOnlyList<Guid>>()
            : await _offices.GetHolderMemberKeysAsync(leadershipKeys, cancellationToken);

        var tagKeys = items
            .SelectMany(item => item.Assignments)
            .Where(a => a.TargetType == AgendaTargetType.Tag && a.CompletionMode == AgendaCompletionMode.PerMember)
            .Select(a => a.TargetKey)
            .Distinct()
            .ToList();
        IReadOnlyDictionary<Guid, IReadOnlyList<Guid>> tagMembers = tagKeys.Count == 0
            ? new Dictionary<Guid, IReadOnlyList<Guid>>()
            : await _tags.GetCarriersAsync(tagKeys, cancellationToken);

        return new AgendaRosterModel(memberGroups, leadershipMembers, tagMembers);
    }
}

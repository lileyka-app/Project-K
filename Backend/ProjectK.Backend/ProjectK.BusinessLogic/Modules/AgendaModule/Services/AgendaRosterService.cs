using ProjectK.BusinessLogic.Modules.AgendaModule.Rules;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Entities.AgendaModule;
using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Extensions;
using ProjectK.Common.Models.AgendaModule;
using ProjectK.Common.Models.KurinModule;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Services;

/// <summary>
/// Who an agenda item reaches: the <see cref="AgendaRosterModel"/> a page of items needs, and the accounts a
/// write notifies. Only the people the targets name are read.
/// </summary>
internal sealed class AgendaRosterService
{
    private readonly IKurinModule _kurin;

    public AgendaRosterService(IKurinModule kurin)
    {
        _kurin = kurin;
    }

    /// <summary>Reads the people the items stand for and the holders of every провід they aim at.</summary>
    public async Task<AgendaRosterModel> LoadAsync(Guid kurinKey, IEnumerable<AgendaItem> items, CancellationToken cancellationToken)
    {
        var list = items as IReadOnlyCollection<AgendaItem> ?? items.ToList();
        var members = await _kurin.ReadMembersAsync(kurinKey, AgendaMemberSelectionRules.ToLabel(list), cancellationToken);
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
            : await _kurin.GetHolderMemberKeysAsync(leadershipKeys, cancellationToken);

        var tagKeys = items
            .SelectMany(item => item.Assignments)
            .Where(a => a.TargetType == AgendaTargetType.Tag && a.CompletionMode == AgendaCompletionMode.PerMember)
            .Select(a => a.TargetKey)
            .Distinct()
            .ToList();
        IReadOnlyDictionary<Guid, IReadOnlyList<Guid>> tagMembers = tagKeys.Count == 0
            ? new Dictionary<Guid, IReadOnlyList<Guid>>()
            : await _kurin.GetCarriersAsync(tagKeys, cancellationToken);

        return new AgendaRosterModel(memberGroups, leadershipMembers, tagMembers);
    }

    /// <summary>
    /// The app-user keys an item's assignments should notify. A member with no linked account is skipped,
    /// and the actor never notifies themselves.
    /// </summary>
    public async Task<IReadOnlyCollection<Guid>> RecipientsAsync(AgendaItem item, Guid actorUserKey, CancellationToken cancellationToken)
    {
        // This runs on every agenda write: only the people the targets reach are read, and the
        // whole kurin only when the kurin itself is a target.
        var members = await _kurin.ReadMembersAsync(item.KurinKey, AgendaMemberSelectionRules.ToNotify(item), cancellationToken);
        var recipients = new HashSet<Guid>();

        foreach (var assignment in item.Assignments)
        {
            switch (assignment.TargetType)
            {
                case AgendaTargetType.Kurin:
                    foreach (var member in members)
                    {
                        AddIfLinked(recipients, member.UserKey);
                    }
                    break;

                case AgendaTargetType.Group:
                    foreach (var member in members.Where(m => m.GroupKey == assignment.TargetKey))
                    {
                        AddIfLinked(recipients, member.UserKey);
                    }
                    break;

                case AgendaTargetType.Member:
                    var target = members.FirstOrDefault(m => m.MemberKey == assignment.TargetKey);
                    AddIfLinked(recipients, target?.UserKey);
                    break;

                case AgendaTargetType.Tag:
                    var carriers = (await _kurin.GetCarriersAsync([assignment.TargetKey], cancellationToken))[assignment.TargetKey];
                    IReadOnlyCollection<KurinMemberModel> carrierAccounts = carriers.Count == 0
                        ? []
                        : await _kurin.GetMembersInKurinAsync(item.KurinKey, new MemberSelectionModel(carriers.ToList(), [], []), cancellationToken);
                    foreach (var carrier in carrierAccounts)
                    {
                        AddIfLinked(recipients, carrier.UserKey);
                    }
                    break;

                case AgendaTargetType.Leadership:
                    var officeUserKeys = await _kurin.GetHolderAccountKeysAsync(assignment.TargetKey, cancellationToken);
                    foreach (var userKey in officeUserKeys)
                    {
                        AddIfLinked(recipients, userKey);
                    }
                    break;
            }
        }

        recipients.Remove(actorUserKey);
        return recipients;
    }

    private static void AddIfLinked(HashSet<Guid> recipients, Guid? userKey)
    {
        if (userKey.HasValue && userKey.Value != Guid.Empty)
        {
            recipients.Add(userKey.Value);
        }
    }
}

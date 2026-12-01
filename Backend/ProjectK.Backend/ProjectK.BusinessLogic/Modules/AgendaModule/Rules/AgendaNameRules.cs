using ProjectK.Common.Entities.AgendaModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Models.MemberModule;
using ProjectK.Common.Rules.KurinModule;
using ProjectK.Common.Rules.MemberModule;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Rules;

/// <summary>
/// What an assignment says it is for when it is aimed at the kurin, a провід or a tag.
/// <para>
/// Who an agenda page names as an author or a mover, and the names the members give them.
/// </para>
/// </summary>
internal static class AgendaNameRules
{
    public const string KurinLabel = "Весь курінь";
    public const string KvLabel = "КВ";
    public const string KurinLeadershipLabel = "Курінний провід";
    public const string GroupLeadershipLabel = "Гуртковий провід";

    /// <summary>What an item aimed at a tag says it is for: everyone carrying it.</summary>
    public static string TagLabel(string? tagName) => tagName is null ? "Усі з тегом" : $"Усі з тегом «{tagName}»";

    public static string LabelFor(LeadershipType type, Guid? groupKey, IReadOnlyDictionary<Guid, string> groupNames) =>
        type switch
        {
            LeadershipType.KV => KvLabel,
            LeadershipType.Kurin => KurinLeadershipLabel,
            LeadershipType.Group when groupKey.HasValue && groupNames.TryGetValue(groupKey.Value, out var name)
                => $"{GroupLeadershipLabel} — {name}",
            _ => GroupLeadershipLabel
        };

    /// <summary>
    /// The members' names by the account they sign in with — the cheap first pass that
    /// <c>AgendaNameService</c> fills in. An empty account key is never an author, so it is left out.
    /// </summary>
    public static IReadOnlyDictionary<Guid, string> FromMembers(IEnumerable<MemberSummaryModel> members)
        => MemberSummaryRules.ByAccount(members.Where(member => member.UserKey != Guid.Empty));

    /// <summary>Authors, and whoever last moved a target or a part, or archived — the board names them all.</summary>
    public static IEnumerable<Guid> AccountsNamedBy(IEnumerable<AgendaItem> items) =>
        items
            .SelectMany(item => item.Assignments
                .SelectMany(a => a.Progress.Select(p => (Guid?)p.ChangedByUserKey).Append(a.StatusChangedByUserKey))
                .Where(key => key.HasValue)
                .Select(key => key!.Value)
                .Append(item.CreatedByUserKey)
                .Concat(item.ArchivedByUserKey is { } archivedBy ? [archivedBy] : []))
            .Where(key => key != Guid.Empty)
            .Distinct();
}

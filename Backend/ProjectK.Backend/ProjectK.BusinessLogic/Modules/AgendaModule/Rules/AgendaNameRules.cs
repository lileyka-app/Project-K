using ProjectK.Common.Enums.KurinModule;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Rules;

/// <summary>What an assignment says it is for when it is aimed at the kurin, a провід or a tag.</summary>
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
}

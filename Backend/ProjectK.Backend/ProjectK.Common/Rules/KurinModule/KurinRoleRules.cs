using System.Text.Json;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.MemberModule;

namespace ProjectK.Common.Rules.KurinModule;

/// <summary>
/// A kurin's own names for the roles it already has: писар becomes «скриптор». Only the name changes;
/// rights still come from the role through <c>RolePermissionRules</c>, so a kurin can rename what it
/// has but never make a role that grants something new. Stored on the kurin as
/// <c>{"Pysar":"Скриптор"}</c>; a role left out keeps its usual name.
/// </summary>
public static class KurinRoleRules
{
    public const int MaxLength = 60;
    public const string InvalidCode = "InvalidRoleNames";
    public const string NotAvailableCode = "RoleNamesNotAvailable";

    /// <summary>
    /// The roles a kurin may rename: its own offices. Гурткові roles stay out, since a kurin that
    /// renames roles has no гуртки.
    /// </summary>
    public static readonly IReadOnlySet<OfficeRole> Renamable = new HashSet<OfficeRole>
    {
        OfficeRole.Kurinnuy, OfficeRole.Suddya, OfficeRole.Pysar, OfficeRole.Skarbnyk,
        OfficeRole.Horunjiy, OfficeRole.Gospodar, OfficeRole.Hronikar, OfficeRole.Instruktor,
        OfficeRole.Vykhovnyk, OfficeRole.Zvyazkovyi, OfficeRole.OtherKurin
    };

    /// <summary>
    /// Whether this kurin may rename its roles. Senior kurins for now; the one place to open it to
    /// УПЮ later.
    /// </summary>
    public static bool IsAvailableFor(Ulad branch) => KurinUladRules.IsSenior(branch);

    /// <summary>
    /// A role as the kurin names it: its own name where it gave one, the same for everyone; otherwise the usual
    /// name, in the feminine form for a пластунка.
    /// </summary>
    public static string Label(OfficeRole role, IReadOnlyDictionary<OfficeRole, string> kurinNames, bool isPlastunka = false) =>
        kurinNames.GetValueOrDefault(role) ?? KurinReportRules.LeadershipRole(role, isPlastunka);

    /// <summary>The kurin's names by role; whatever it cannot read it skips, so a bad row costs a name, not the page.</summary>
    public static IReadOnlyDictionary<OfficeRole, string> Read(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new Dictionary<OfficeRole, string>();
        }

        try
        {
            var raw = JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? [];
            return raw
                .Where(pair => Enum.TryParse<OfficeRole>(pair.Key, out var role) && Renamable.Contains(role) && !string.IsNullOrWhiteSpace(pair.Value))
                .ToDictionary(pair => Enum.Parse<OfficeRole>(pair.Key), pair => pair.Value.Trim());
        }
        catch (JsonException)
        {
            return new Dictionary<OfficeRole, string>();
        }
    }

    /// <summary>
    /// Checks names as the settings send them and turns them into what the kurin stores: blank names
    /// dropped, the rest trimmed. Null when something cannot be a role name.
    /// </summary>
    public static string? Normalize(IReadOnlyDictionary<string, string?> names, out bool valid)
    {
        valid = true;
        var kept = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var (key, value) in names)
        {
            if (!Enum.TryParse<OfficeRole>(key, out var role) || !Renamable.Contains(role))
            {
                valid = false;
                return null;
            }

            var name = value?.Trim();
            if (string.IsNullOrEmpty(name))
            {
                continue;
            }

            if (name.Length > MaxLength)
            {
                valid = false;
                return null;
            }

            kept[role.ToString()] = name;
        }

        return kept.Count == 0 ? null : JsonSerializer.Serialize(kept, NamesJson);
    }

    private static readonly JsonSerializerOptions NamesJson =
        new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
}

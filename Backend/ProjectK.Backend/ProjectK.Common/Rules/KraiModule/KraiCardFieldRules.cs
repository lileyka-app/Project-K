using System.Text.Json;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.Common.Rules.KraiModule;

/// <summary>
/// <para>
/// How a kurin's hidden card fields are kept in one column.
/// </para>
/// <para>
/// How a member's values of their край's own card fields are kept in one column.
/// </para>
/// </summary>
public static class KraiCardFieldRules
{
    public const string Required = "required";
    public const string Optional = "optional";
    public const string Hidden = "hidden";

    public const string Text = "text";
    public const string Date = "date";

    public const string MiddleName = "middleName";
    public const string PhoneNumber = "phoneNumber";
    public const string Address = "address";
    public const string School = "school";

    /// <summary>Mother's and father's name and phone, as one block of the card.</summary>
    public const string Parents = "parents";

    /// <summary>
    /// The card's fields a край may make optional or hide, each with how it works without a
    /// profile. Name, email and date of birth are not here: an account and the age rules need them.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> Configurable = new Dictionary<string, string>
    {
        [MiddleName] = Required,
        [PhoneNumber] = Required,
        [Address] = Optional,
        [School] = Optional,
        [Parents] = Optional
    };

    /// <summary>How the card names its configurable fields to people.</summary>
    public static readonly IReadOnlyDictionary<string, string> Labels = new Dictionary<string, string>
    {
        [MiddleName] = "По батькові",
        [PhoneNumber] = "Номер телефону",
        [Address] = "Адреса",
        [School] = "Школа",
        [Parents] = "Контакти батьків"
    };

    public static readonly IReadOnlyList<string> Modes = [Required, Optional, Hidden];
    public static readonly IReadOnlyList<string> Types = [Text, Date];

    /// <inheritdoc cref="JsonListRules.ReadStrings"/>
    public static IReadOnlyList<string> ReadHidden(string? json) => JsonListRules.ReadStrings(json);

    public static string? WriteHidden(IEnumerable<string> keys)
    {
        var list = keys.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        return list.Count == 0 ? null : JsonSerializer.Serialize(list);
    }

    public static Dictionary<string, string> ReadExtras(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new Dictionary<string, string>(StringComparer.Ordinal);
        }

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json) is { } values
                ? new Dictionary<string, string>(values, StringComparer.Ordinal)
                : new Dictionary<string, string>(StringComparer.Ordinal);
        }
        catch (JsonException)
        {
            return new Dictionary<string, string>(StringComparer.Ordinal);
        }
    }

    public static string? WriteExtras(IReadOnlyDictionary<string, string> values)
    {
        return values.Count == 0
            ? null
            : JsonSerializer.Serialize(values.OrderBy(pair => pair.Key, StringComparer.Ordinal).ToDictionary(pair => pair.Key, pair => pair.Value));
    }
}

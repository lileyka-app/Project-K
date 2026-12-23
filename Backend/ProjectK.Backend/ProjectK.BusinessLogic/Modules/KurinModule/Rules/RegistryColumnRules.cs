using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Rules;

/// <summary>
/// What each registry column id means. The ids are the frontend's — the screen owns which columns
/// exist and what they are called, and this is the same list on the writing side.
/// <para>
/// Кожен ступінь — колонка <c>level:&lt;PlastLevel&gt;</c>, тож новий ступінь з'являється тут сам,
/// щойно потрапляє в enum. Іменовані колонки доводиться додавати руками; колонка, якої тут немає,
/// просто не вивантажується.
/// </para>
/// <para>
/// Підписи ступенів беруться з <see cref="PlastLevelRules"/> — того самого місця, звідки їх бере
/// звіт куреня. Свою таблицю тут тримати не можна: два підписи одного ступеня в одному релізі
/// вже траплялися.
/// </para>
/// </summary>
internal static class RegistryColumnRules
{
    private sealed record Column(string Header, Func<MemberDto, SheetCellModel> ReadCell);

    private static readonly IReadOnlyDictionary<string, Column> Named =
        new Dictionary<string, Column>(StringComparer.Ordinal)
        {
            ["dateOfBirth"] = new("Дата народження", m => SheetCellModel.Of(m.DateOfBirth)),
            ["plastLevel"] = new("Пластовий ступінь", m => SheetCellModel.Of(LevelName(m))),
            ["groupName"] = new("Гурток", m => SheetCellModel.Of(m.GroupName)),
            ["mentoredGroups"] = new("Гурток (закріплення)", m => SheetCellModel.Of(
                m.MentoredGroupNames.Count == 0 ? null : string.Join(", ", m.MentoredGroupNames))),
            ["phoneNumber"] = new("Телефон", m => SheetCellModel.Of(m.PhoneNumber)),
            ["email"] = new("Пошта", m => SheetCellModel.Of(m.Email)),
            ["address"] = new("Адреса", m => SheetCellModel.Of(m.Address)),
            ["school"] = new("Школа", m => SheetCellModel.Of(m.School))
        };

    /// <summary>The kurin's tags on a person, by name, separated by commas. Its names come from the kurin.</summary>
    public const string Tags = "tags";

    /// <summary>The column's heading, or null when nothing here answers to that id.</summary>
    public static string? HeaderFor(string columnId)
    {
        if (columnId == Tags)
        {
            return "Теги";
        }

        if (Named.TryGetValue(columnId, out var named))
        {
            return named.Header;
        }

        return TryLevel(columnId, out var level) ? PlastLevelRules.Of(level) : null;
    }

    /// <summary>This person's value in that column. <paramref name="tagNames"/> names the kurin's tags.</summary>
    public static SheetCellModel Read(string columnId, MemberDto member, IReadOnlyDictionary<Guid, string> tagNames)
    {
        if (columnId == Tags)
        {
            var names = member.TagKeys
                .Where(tagNames.ContainsKey)
                .Select(key => tagNames[key])
                .Order(StringComparer.CurrentCulture)
                .ToList();
            return SheetCellModel.Of(names.Count == 0 ? null : string.Join(", ", names));
        }

        if (Named.TryGetValue(columnId, out var named))
        {
            return named.ReadCell(member);
        }

        if (!TryLevel(columnId, out var level))
        {
            return SheetCellModel.Of((string?)null);
        }

        var reached = member.PlastLevelHistories.FirstOrDefault(history => history.PlastLevel == level);
        return SheetCellModel.Of(reached?.DateAchieved);
    }

    private static bool TryLevel(string columnId, out PlastLevel level)
    {
        level = default;
        const string prefix = "level:";
        return columnId.StartsWith(prefix, StringComparison.Ordinal)
               && Enum.TryParse(columnId[prefix.Length..], out level)
               && Enum.IsDefined(level);
    }

    private static string? LevelName(MemberDto member)
        => member.LatestPlastLevel is { } level
            ? PlastLevelRules.Of(level, PlastLevelRules.CarriedSkob(member.PlastLevelHistories.Select(history => history.PlastLevel)), member.IsPlastunka)
            : null;
}

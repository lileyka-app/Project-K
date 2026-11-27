using ProjectK.Common.Enums.KurinModule;

namespace ProjectK.Common.Rules.IdentityModule;

/// <summary>
/// The canonical grouping of діловодські offices under each провід (курінний / гуртковий / КВ).
/// This is the backend mirror of the frontend <c>LEADERSHIP_ROLE_MAP</c> and the single source for
/// which (<see cref="LeadershipType"/>, <see cref="OfficeRole"/>) pairs are valid — used to seed
/// the system-role set and to enumerate assignable offices.
/// </summary>
public static class LeadershipOfficeRules
{
    private static readonly OfficeRole[] CommonOffices =
    {
        OfficeRole.Suddya,
        OfficeRole.Pysar,
        OfficeRole.Skarbnyk,
        OfficeRole.Horunjiy,
        OfficeRole.Gospodar,
        OfficeRole.Hronikar
    };

    public static readonly IReadOnlyDictionary<LeadershipType, IReadOnlyList<OfficeRole>> Grouping =
        new Dictionary<LeadershipType, IReadOnlyList<OfficeRole>>
        {
            [LeadershipType.Kurin] = new[] { OfficeRole.Kurinnuy }
                .Concat(CommonOffices)
                .Append(OfficeRole.OtherKurin)
                .ToArray(),

            [LeadershipType.Group] = new[] { OfficeRole.Hurtkoviy }
                .Concat(CommonOffices)
                .Append(OfficeRole.OtherGroup)
                .ToArray(),

            [LeadershipType.KV] = new[]
            {
                OfficeRole.Instruktor,
                OfficeRole.Vykhovnyk,
                OfficeRole.Zvyazkovyi
            }
        };

    /// <summary>Every valid (провід, офіс) pair, flattened.</summary>
    public static IEnumerable<(LeadershipType Type, OfficeRole Role)> All() =>
        Grouping.SelectMany(pair => pair.Value.Select(role => (pair.Key, role)));
}

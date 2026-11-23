using ProjectK.BusinessLogic.Modules.AgendaModule.Rules;
using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Rules.KurinModule;
using ProjectK.Common.Rules.MemberModule;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Models;

/// <summary>
/// The targets of a task or event named the way the calendar names them, for the kurin's journal;
/// read by <c>AgendaTargetNameService</c>.
/// </summary>
internal sealed class AgendaTargetNamesModel
{
    private const string UnknownGroup = "Гурток";
    private const string UnknownMember = "Людина";

    private readonly IReadOnlyDictionary<Guid, string> _groups;
    private readonly IReadOnlyDictionary<Guid, string> _members;
    private readonly IReadOnlyDictionary<Guid, string> _leaderships;
    private readonly IReadOnlyDictionary<Guid, string> _tags;

    public AgendaTargetNamesModel(
        IReadOnlyDictionary<Guid, string> groups,
        IReadOnlyDictionary<Guid, string> members,
        IReadOnlyDictionary<Guid, string> leaderships,
        IReadOnlyDictionary<Guid, string> tags)
    {
        _groups = groups;
        _members = members;
        _leaderships = leaderships;
        _tags = tags;
    }

    /// <summary>
    /// The targets as one line — the kurin first, then проводи, tags, гуртки and people, each by name —
    /// or null when there are none.
    /// </summary>
    public string? Describe(IEnumerable<(AgendaTargetType Type, Guid Key)> targets)
    {
        var names = targets
            .Distinct()
            .Select(target => (target.Type, Name: NameOf(target.Type, target.Key)))
            .OrderBy(target => Order(target.Type))
            .ThenBy(target => target.Name, StringComparer.Ordinal)
            .Select(target => target.Name)
            .ToList();

        return names.Count == 0 ? null : string.Join(", ", names);
    }

    private string NameOf(AgendaTargetType type, Guid key) => type switch
    {
        AgendaTargetType.Kurin => AgendaNameRules.KurinLabel,
        AgendaTargetType.Group => _groups.GetValueOrDefault(key, UnknownGroup),
        AgendaTargetType.Member => _members.GetValueOrDefault(key, UnknownMember),
        AgendaTargetType.Leadership => _leaderships.GetValueOrDefault(key, AgendaNameRules.GroupLeadershipLabel),
        AgendaTargetType.Tag => _tags.GetValueOrDefault(key, AgendaNameRules.TagLabel(null)),
        _ => type.ToString()
    };

    private static int Order(AgendaTargetType type) => type switch
    {
        AgendaTargetType.Kurin => 0,
        AgendaTargetType.Leadership => 1,
        AgendaTargetType.Tag => 2,
        AgendaTargetType.Group => 3,
        _ => 4
    };
}

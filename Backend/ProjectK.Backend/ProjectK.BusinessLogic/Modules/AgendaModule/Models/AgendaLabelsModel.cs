using ProjectK.Common.Entities.AgendaModule;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Models;

/// <summary>
/// Name lookups used to label agenda assignments and creators, read for the items on the page by
/// <c>AgendaNameService</c>.
/// </summary>
internal sealed record AgendaLabelsModel(
    IReadOnlyDictionary<Guid, string> GroupNames,
    IReadOnlyDictionary<Guid, string> MemberNames,
    IReadOnlyDictionary<Guid, string> CreatorNames,
    IReadOnlyDictionary<Guid, string> TargetLabels,
    IReadOnlyDictionary<Guid, AgendaCategory> Categories,
    IReadOnlyDictionary<Guid, Guid?> MemberGroups);

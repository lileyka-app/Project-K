using ProjectK.BusinessLogic.Modules.AgendaModule.Models;
using ProjectK.BusinessLogic.Modules.AgendaModule.Rules;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.AgendaModule;
using ProjectK.Common.Extensions;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Services;

/// <summary>
/// Reads the names a page of items labels its assignments and creators with: only the people the
/// items name, not the whole kurin.
/// </summary>
internal sealed class AgendaNameService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMembershipDirectory _memberships;
    private readonly IOfficeDirectory _offices;
    private readonly IKurinDirectory _kurins;
    private readonly IKurinTagDirectory _tags;

    public AgendaNameService(IUnitOfWork unitOfWork, IMembershipDirectory memberships, IOfficeDirectory offices, IKurinDirectory kurins, IKurinTagDirectory tags)
    {
        _unitOfWork = unitOfWork;
        _memberships = memberships;
        _offices = offices;
        _kurins = kurins;
        _tags = tags;
    }

    public async Task<AgendaNamesModel> LoadAsync(Guid kurinKey, IEnumerable<AgendaItem> items, CancellationToken cancellationToken)
    {
        var groupNames = await _kurins.GetGroupNamesAsync(kurinKey, cancellationToken);
        var members = await _memberships.ReadMembersAsync(kurinKey, AgendaMemberSelectionRules.ToLabel(items), cancellationToken);

        var memberNames = members.ToDictionary(m => m.MemberKey, m => m.Person.FullName);

        // Creators are app users; resolve their display name through the linked member record.
        var creatorNames = AgendaCreatorRules.FromMembers(members.Select(m => m.Person));

        var leadershipRefs = await _offices.GetLeadershipsInKurinAsync(kurinKey, cancellationToken);
        // Проводи and tags are named by the kurin, not by a person or a гурток; one table labels both.
        var targetLabels = leadershipRefs.ToDictionary(
            r => r.LeadershipKey,
            r => AgendaNameRules.LabelFor(r.Type, r.GroupKey, groupNames));
        foreach (var tag in await _tags.GetTagsAsync(kurinKey, cancellationToken))
        {
            targetLabels[tag.KurinTagKey] = AgendaNameRules.TagLabel(tag.Name);
        }

        // Include archived groups so historical items still resolve their colour/icon.
        var categories = (await _unitOfWork.AgendaCategories.GetForKurinAsync(kurinKey, includeArchived: true, cancellationToken))
            .ToDictionary(c => c.AgendaCategoryKey);

        var memberGroups = members.GroupBy(m => m.MemberKey).ToDictionary(g => g.Key, g => g.First().GroupKey);

        return new AgendaNamesModel(groupNames, memberNames, creatorNames, targetLabels, categories, memberGroups);
    }
}

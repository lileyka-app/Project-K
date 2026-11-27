using MediatR;
using ProjectK.BusinessLogic.Modules.AgendaModule.Rules;
using ProjectK.BusinessLogic.Modules.AgendaModule.Services;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.AgendaModule;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Features.Agenda;

/// <summary>The "Assign for" tree, trimmed to what the current user is allowed to target.</summary>
public sealed record GetAssignTargetsQuery(Guid KurinKey)
    : IRequest<ServiceResult<AgendaAssignTargetsDto>>;

internal sealed class GetAssignTargetsQueryHandler
    : IRequestHandler<GetAssignTargetsQuery, ServiceResult<AgendaAssignTargetsDto>>
{
    private readonly IMembershipDirectory _memberships;
    private readonly IAgendaAccessService _access;
    private readonly IKurinTagDirectory _tags;
    private readonly IKurinDirectory _kurins;
    private readonly IOfficeDirectory _offices;

    public GetAssignTargetsQueryHandler(
        IMembershipDirectory memberships,
        IAgendaAccessService access,
        IKurinTagDirectory tags,
        IKurinDirectory kurins,
        IOfficeDirectory offices)
    {
        _memberships = memberships;
        _access = access;
        _tags = tags;
        _kurins = kurins;
        _offices = offices;
    }

    public async Task<ServiceResult<AgendaAssignTargetsDto>> Handle(GetAssignTargetsQuery request, CancellationToken cancellationToken)
    {
        // The same reach the create handler checks target by target, worked out once for the tree,
        // so the tree never offers what a save would refuse.
        var reach = await _access.GetAssignScopeAsync(request.KurinKey, cancellationToken);
        if (!reach.CanAuthor)
        {
            return ServiceResult<AgendaAssignTargetsDto>.Failure(
                ResultType.Forbidden, AgendaErrors.AgendaAuthorForbidden, "The kurin's policy lets this user assign nothing.");
        }

        var groupNames = await _kurins.GetGroupNamesAsync(request.KurinKey, cancellationToken);
        var members = await _memberships.GetMembersInKurinAsync(request.KurinKey, cancellationToken);

        var leaderships = await _offices.GetLeadershipsInKurinAsync(request.KurinKey, cancellationToken);
        var groupLeaderships = leaderships
            .Where(l => l.Type == LeadershipType.Group && l.GroupKey.HasValue)
            .GroupBy(l => l.GroupKey!.Value)
            .ToDictionary(g => g.Key, g => g.First());

        // People in no гурток are picked one by one: the КВ's under the КВ, everyone else on their own.
        // In a senior kurin, with no гуртки at all, that is the whole kurin.
        AgendaMemberTargetDto Person(KurinMemberModel m) => new()
        {
            MemberKey = m.MemberKey,
            FullName = m.Person.FullName,
            CanTarget = reach.ReachesMember(m.GroupKey, m.UserKey)
        };
        var unplaced = members.Where(m => m.GroupKey is null).OrderBy(m => m.Person.LastName).ToList();
        var kv = leaderships.FirstOrDefault(l => l.Type == LeadershipType.KV);
        var kvMembers = kv is null
            ? new HashSet<Guid>()
            : (await _offices.GetHolderMemberKeysAsync([kv.LeadershipKey], cancellationToken)).GetValueOrDefault(kv.LeadershipKey, []).ToHashSet();

        var kurinLeaderships = leaderships
            .Where(l => l.Type is LeadershipType.KV or LeadershipType.Kurin)
            .OrderBy(l => l.Type)
            .Select(l => new AgendaLeadershipTargetDto
            {
                LeadershipKey = l.LeadershipKey,
                Label = AgendaNameRules.LabelFor(l.Type, l.GroupKey, groupNames),
                CanTarget = reach.ReachesProvid(null),
                Members = l.Type == LeadershipType.KV
                    ? unplaced.Where(m => kvMembers.Contains(m.MemberKey)).Select(Person).ToList()
                    : []
            })
            .ToList();

        var groupTargets = groupNames
            .Select(g => (GroupKey: g.Key, Name: g.Value))
            .OrderBy(g => g.Name)
            .Select(g => new AgendaGroupTargetDto
            {
                GroupKey = g.GroupKey,
                Name = g.Name,
                CanTargetGroup = reach.ReachesGroup(g.GroupKey),
                Leadership = groupLeaderships.TryGetValue(g.GroupKey, out var office)
                    ? new AgendaLeadershipTargetDto
                    {
                        LeadershipKey = office.LeadershipKey,
                        Label = AgendaNameRules.LabelFor(office.Type, office.GroupKey, groupNames),
                        CanTarget = reach.ReachesProvid(g.GroupKey),
                        Members = []
                    }
                    : null,
                Members = members
                    .Where(m => m.GroupKey == g.GroupKey)
                    .OrderBy(m => m.Person.LastName)
                    .Select(m => new AgendaMemberTargetDto
                    {
                        MemberKey = m.MemberKey,
                        FullName = m.Person.FullName,
                        CanTarget = reach.ReachesMember(m.GroupKey, m.UserKey)
                    })
                    .ToList()
            })
            .Where(g => g.CanTargetGroup || g.Leadership?.CanTarget == true || g.Members.Any(m => m.CanTarget))
            .ToList();

        // Tags are offered only while the kurin uses them; an item aimed at one earlier keeps it.
        var tagTargets = new List<AgendaTagTargetDto>();
        if (reach.ReachesTags && await _tags.IsEnabledAsync(request.KurinKey, cancellationToken))
        {
            tagTargets = (await _tags.GetTagsAsync(request.KurinKey, cancellationToken))
                .Select(tag => new AgendaTagTargetDto { KurinTagKey = tag.KurinTagKey, Name = tag.Name, ColorHex = tag.ColorHex })
                .ToList();
        }

        var response = new AgendaAssignTargetsDto
        {
            CanTargetKurin = reach.ReachesKurin,
            KurinKey = request.KurinKey,
            KurinLabel = AgendaNameRules.KurinLabel,
            KurinLeaderships = kurinLeaderships,
            Groups = groupTargets,
            UnplacedMembers = unplaced.Where(m => !kvMembers.Contains(m.MemberKey)).Select(Person).Where(p => p.CanTarget).ToList(),
            Tags = tagTargets
        };

        return new ServiceResult<AgendaAssignTargetsDto>(ResultType.Success, response);
    }
}

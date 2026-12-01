using MediatR;
using Microsoft.AspNetCore.Identity;
using ProjectK.BusinessLogic.Modules.AgendaModule.Features;
using ProjectK.BusinessLogic.Modules.AgendaModule.Rules;
using ProjectK.BusinessLogic.Modules.AgendaModule.Services;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.NotificationsModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.AgendaModule;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.AgendaModule;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Features.Agenda;

/// <summary>One task as the viewer sees it — what the dialog re-reads after a part moves.</summary>
public sealed record GetAgendaItemQuery(Guid AgendaItemKey) : IRequest<ServiceResult<AgendaItemDto>>;

internal sealed class GetAgendaItemQueryHandler : IRequestHandler<GetAgendaItemQuery, ServiceResult<AgendaItemDto>>
{
    private readonly IUnitOfWork _uow;
    private readonly IKurinModule _kurin;
    private readonly IAgendaAccessService _access;
    private readonly ICurrentUserContext _currentUser;
    private readonly UserManager<AppUser> _userManager;
    private readonly AgendaNameService _names;
    private readonly AgendaRosterService _roster;

    public GetAgendaItemQueryHandler(IUnitOfWork uow, IKurinModule memberships, IAgendaAccessService access, ICurrentUserContext currentUser, UserManager<AppUser> userManager, AgendaNameService names, AgendaRosterService roster)
    {
        _uow = uow;
        _kurin = memberships;
        _access = access;
        _currentUser = currentUser;
        _userManager = userManager;
        _names = names;
        _roster = roster;
    }

    public async Task<ServiceResult<AgendaItemDto>> Handle(GetAgendaItemQuery request, CancellationToken cancellationToken)
    {
        var item = await _uow.AgendaItems.GetByKeyWithAssignmentsAsync(request.AgendaItemKey, cancellationToken);
        if (item is null || item.KurinKey != _currentUser.KurinKey)
        {
            return AgendaErrors.NotFound<AgendaItemDto>();
        }

        var viewer = await _access.BuildViewerAsync(item.KurinKey, cancellationToken);
        // Not found rather than forbidden: an item one may not see is not confirmed to exist.
        if (!AgendaAccessService.IsVisibleTo(item, viewer))
        {
            return AgendaErrors.NotFound<AgendaItemDto>();
        }

        var lookups = await _names.LoadAsync(item.KurinKey, [item], cancellationToken);
        var roster = await _roster.LoadAsync(lookups.MemberGroups, [item], cancellationToken);
        var userNames = await _names.ResolveAsync(lookups.CreatorNames, [item], cancellationToken);

        return new ServiceResult<AgendaItemDto>(ResultType.Success,
            AgendaItemMapping.Create(item, viewer, AgendaNameRules.KurinLabel, lookups.GroupNames, lookups.MemberNames, userNames, lookups.TargetLabels, lookups.Categories, roster));
    }
}

/// <summary>
/// Calendar feed: dated items in the window that the current user may see. With
/// <see cref="IncludeKurinSchedules"/> («Графіки гуртків») it also carries every event of a group
/// marked «графік куреня», as <see cref="AgendaAudience.Schedule"/>; without it those are left out
/// for everyone, whole-kurin viewers too, so the switch means the same to all.
/// </summary>
public sealed record GetAgendaItemsQuery(Guid KurinKey, DateTime? FromUtc, DateTime? ToUtc, bool IncludeKurinSchedules = false)
    : IRequest<ServiceResult<IEnumerable<AgendaItemDto>>>;

internal sealed class GetAgendaItemsQueryHandler
    : IRequestHandler<GetAgendaItemsQuery, ServiceResult<IEnumerable<AgendaItemDto>>>
{
    private readonly IUnitOfWork _uow;
    private readonly IKurinModule _kurin;
    private readonly IAgendaAccessService _access;
    private readonly UserManager<AppUser> _userManager;
    private readonly TimeProvider _timeProvider;
    private readonly IKraiModule _profiles;
    private readonly AgendaNameService _names;
    private readonly AgendaRosterService _roster;

    public GetAgendaItemsQueryHandler(IUnitOfWork uow,
        IKurinModule memberships, IAgendaAccessService access, UserManager<AppUser> userManager, TimeProvider timeProvider,
        IKraiModule profiles, AgendaNameService names, AgendaRosterService roster)
    {
        _uow = uow;
        _kurin = memberships;
        _access = access;
        _userManager = userManager;
        _timeProvider = timeProvider;
        _profiles = profiles;
        _names = names;
        _roster = roster;
    }

    public async Task<ServiceResult<IEnumerable<AgendaItemDto>>> Handle(GetAgendaItemsQuery request, CancellationToken cancellationToken)
    {
        var viewer = await _access.BuildViewerAsync(request.KurinKey, cancellationToken);

        var items = (await _uow.AgendaItems.GetForViewerAsync(
            viewer.ToScope(),
            request.FromUtc,
            request.ToUtc,
            onlyDated: true,
            kind: null,
            cancellationToken,
            includeKurinSchedules: request.IncludeKurinSchedules)).ToList();

        var lookups = await _names.LoadAsync(request.KurinKey, items, cancellationToken);
        var creatorNames = await _names.ResolveAsync(lookups.CreatorNames, items, cancellationToken);
        var roster = await _roster.LoadAsync(lookups.MemberGroups, items, cancellationToken);

        // Recurring items are expanded into one row per occurrence inside the query window; one-offs pass
        // through unchanged. A missing window is bounded so an open-ended series can't expand forever.
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var windowFrom = request.FromUtc ?? now.AddMonths(-6);
        var windowTo = request.ToUtc ?? now.AddMonths(12);
        var zone = await _profiles.ForKurinAsync(request.KurinKey, cancellationToken);

        var responses = items
            .SelectMany(item => item.RecurrenceFrequency == RecurrenceFrequency.None
                ? new[] { AgendaItemMapping.Create(item, viewer, AgendaNameRules.KurinLabel, lookups.GroupNames, lookups.MemberNames, creatorNames, lookups.TargetLabels, lookups.Categories, roster) }
                : AgendaRecurrenceRules.Expand(item, windowFrom, windowTo, zone)
                    .Select(occ => AgendaItemMapping.Create(item, viewer, AgendaNameRules.KurinLabel, lookups.GroupNames, lookups.MemberNames, creatorNames, lookups.TargetLabels, lookups.Categories, roster, occ.StartUtc, occ.EndUtc)))
            .Where(r => request.IncludeKurinSchedules || r.Audience != AgendaAudience.Schedule)
            .OrderBy(r => r.StartUtc)
            .ToList();

        return new ServiceResult<IEnumerable<AgendaItemDto>>(ResultType.Success, responses);
    }
}

/// <summary>
/// Who answered one occurrence of an event's invitation, with confirmed/waitlist ranking and the
/// caller's own choice. <paramref name="OccurrenceStartUtc"/> is null for a one-off event.
/// </summary>
public sealed record GetAgendaResponsesQuery(Guid AgendaItemKey, DateTime? OccurrenceStartUtc) : IRequest<ServiceResult<AgendaResponsesDto>>;

internal sealed class GetAgendaResponsesQueryHandler : IRequestHandler<GetAgendaResponsesQuery, ServiceResult<AgendaResponsesDto>>
{
    private readonly IUnitOfWork _uow;
    private readonly IKurinModule _kurin;
    private readonly IAgendaAccessService _access;
    private readonly ICurrentUserContext _currentUser;
    private readonly IKraiModule _profiles;

    public GetAgendaResponsesQueryHandler(IUnitOfWork uow, IKurinModule memberships, IAgendaAccessService access, ICurrentUserContext currentUser, IKraiModule profiles)
    {
        _uow = uow;
        _kurin = memberships;
        _access = access;
        _currentUser = currentUser;
        _profiles = profiles;
    }

    public async Task<ServiceResult<AgendaResponsesDto>> Handle(GetAgendaResponsesQuery request, CancellationToken cancellationToken)
    {
        var item = await _uow.AgendaItems.GetByKeyWithAssignmentsAsync(request.AgendaItemKey, cancellationToken);
        if (item is null)
        {
            return AgendaErrors.NotFound<AgendaResponsesDto>();
        }

        if (item.Kind != AgendaItemKind.Event)
        {
            return ServiceResult<AgendaResponsesDto>.Failure(ResultType.BadRequest, AgendaErrors.AgendaNotEvent, "Only events accept RSVPs.");
        }

        // Bind to the caller's kurin scope: CanSeeWholeKurin is role-derived, so without this a manager of
        // one kurin could read another kurin's event RSVPs by key.
        if (item.KurinKey != _currentUser.KurinKey)
        {
            return AgendaErrors.OtherKurin<AgendaResponsesDto>();
        }

        var viewer = await _access.BuildViewerAsync(item.KurinKey, cancellationToken);
        if (!AgendaAccessService.IsVisibleTo(item, viewer))
        {
            return ServiceResult<AgendaResponsesDto>.Failure(ResultType.Forbidden, AgendaErrors.AgendaNotVisible, "You cannot view this event.");
        }

        var zone = await _profiles.ForKurinAsync(item.KurinKey, cancellationToken);
        if (!AgendaRecurrenceRules.TryResolveKey(item, request.OccurrenceStartUtc, zone, out var occurrenceKey))
        {
            return ServiceResult<AgendaResponsesDto>.Failure(ResultType.BadRequest, AgendaErrors.AgendaNotOccurrence, "The event has no occurrence starting at that time.");
        }

        var responses = await _uow.AgendaResponses.GetForItemAsync(item.AgendaItemKey, occurrenceKey, cancellationToken);
        var names = AgendaNameRules.FromMembers((await _kurin.GetMembersInKurinAsync(item.KurinKey, cancellationToken)).Select(person => person.Person));

        int? capacity = null;
        var waitlistEnabled = false;
        if (item.AgendaCategoryKey.HasValue)
        {
            var category = await _uow.AgendaCategories.GetByKeyAsync(item.AgendaCategoryKey.Value, cancellationToken);
            capacity = category?.Capacity;
            waitlistEnabled = category?.WaitlistEnabled ?? false;
        }

        var picture = AgendaResponseRules.Project(item.AgendaItemKey, occurrenceKey, responses, capacity, waitlistEnabled, names, _currentUser.UserId);
        return new ServiceResult<AgendaResponsesDto>(ResultType.Success, picture);
    }
}

/// <summary>The "Assign for" tree, trimmed to what the current user is allowed to target.</summary>
public sealed record GetAssignTargetsQuery(Guid KurinKey)
    : IRequest<ServiceResult<AgendaAssignTargetsDto>>;

internal sealed class GetAssignTargetsQueryHandler
    : IRequestHandler<GetAssignTargetsQuery, ServiceResult<AgendaAssignTargetsDto>>
{
    private readonly IKurinModule _kurin;
    private readonly IAgendaAccessService _access;

    public GetAssignTargetsQueryHandler(
        IKurinModule memberships,
        IAgendaAccessService access)
    {
        _kurin = memberships;
        _access = access;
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

        var groupNames = await _kurin.GetGroupNamesAsync(request.KurinKey, cancellationToken);
        var members = await _kurin.GetMembersInKurinAsync(request.KurinKey, cancellationToken);

        var leaderships = await _kurin.GetLeadershipsInKurinAsync(request.KurinKey, cancellationToken);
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
            : (await _kurin.GetHolderMemberKeysAsync([kv.LeadershipKey], cancellationToken)).GetValueOrDefault(kv.LeadershipKey, []).ToHashSet();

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
        if (reach.ReachesTags && await _kurin.IsEnabledAsync(request.KurinKey, cancellationToken))
        {
            tagTargets = (await _kurin.GetTagsAsync(request.KurinKey, cancellationToken))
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

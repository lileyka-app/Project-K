using MediatR;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.BusinessLogic.Shared.Rules;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Group;

public sealed class ExistsGroupByKeyQuery(Guid groupKey) : IRequest<ServiceResult<bool>>
{
    public Guid GroupKey { get; set; } = groupKey;
}

internal sealed class ExistsGroupByKeyQueryHandler : IRequestHandler<ExistsGroupByKeyQuery, ServiceResult<bool>>
{
    private readonly IUnitOfWork _unitOfWork;
    public ExistsGroupByKeyQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }
    public async Task<ServiceResult<bool>> Handle(ExistsGroupByKeyQuery request, CancellationToken cancellationToken)
    {
        var exists = await _unitOfWork.Groups.ExistsAsync(request.GroupKey, cancellationToken);
        return new ServiceResult<bool>(Common.Enums.Shared.ResultType.Success, exists);
    }
}

public sealed class GetGroupByKeyQuery : IRequest<ServiceResult<GroupDto>>
{
    public Guid GroupKey { get; set; }
    public GetGroupByKeyQuery(Guid groupKey)
    {
        GroupKey = groupKey;
    }
}

internal sealed class GetGroupByKeyQueryHandler : IRequestHandler<GetGroupByKeyQuery, ServiceResult<GroupDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBlobReadLinkService _links;
    private readonly IBackendCacheService _cache;
    public GetGroupByKeyQueryHandler(IUnitOfWork unitOfWork, IBlobReadLinkService links, IBackendCacheService cache)
    {
        _unitOfWork = unitOfWork;
        _links = links;
        _cache = cache;
    }

    public async Task<ServiceResult<GroupDto>> Handle(GetGroupByKeyQuery request, CancellationToken cancellationToken)
    {
        return await _cache.GetOrCreateAsync(
            BackendCacheRules.GroupReads,
            $"by-key:{request.GroupKey}",
            async token =>
            {
                var group = await _unitOfWork.Groups.GetByKeyAsync(request.GroupKey, token);

                if (group is null)
                {
                    return KurinErrors.GroupMissing<GroupDto>();
                }

                var response = group.ToDto(_links);

                return new ServiceResult<GroupDto>(ResultType.Success, response);
            },
            cancellationToken);
    }
}

/// <summary>
/// One гурток's probe edition, read for its own page: the editions on offer and the one гурток, the
/// same shape the kurin's settings read. Held to whoever may switch this гурток, like the switch itself.
/// </summary>
public sealed record GetGroupProbeEditionsQuery(Guid GroupKey) : IRequest<ServiceResult<KurinProbeEditionsDto>>;

internal sealed class GetGroupProbeEditionsQueryHandler : IRequestHandler<GetGroupProbeEditionsQuery, ServiceResult<KurinProbeEditionsDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ProbeEditionStandingService _standings;

    public GetGroupProbeEditionsQueryHandler(IUnitOfWork unitOfWork, ProbeEditionStandingService standings)
    {
        _unitOfWork = unitOfWork;
        _standings = standings;
    }

    public async Task<ServiceResult<KurinProbeEditionsDto>> Handle(GetGroupProbeEditionsQuery request, CancellationToken cancellationToken)
    {
        var group = await _unitOfWork.Groups.GetByKeyAsync(request.GroupKey, cancellationToken);
        var kurin = group is null ? null : await _unitOfWork.Kurins.GetByKeyAsync(group.KurinKey, cancellationToken);
        if (group is null || kurin is null)
        {
            return KurinErrors.GroupMissing<KurinProbeEditionsDto>();
        }

        return new ServiceResult<KurinProbeEditionsDto>(ResultType.Success, await _standings.ReadAsync(kurin, [group], cancellationToken));
    }
}

public sealed class GetGroupsQuery : IRequest<ServiceResult<IEnumerable<GroupDto>>>
{
    public Guid KurinKey { get; set; }
    public GetGroupsQuery(Guid kurinKey)
    {
        KurinKey = kurinKey;
    }
}

internal sealed class GetGroupsQueryHandler : IRequestHandler<GetGroupsQuery, ServiceResult<IEnumerable<GroupDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBlobReadLinkService _links;
    private readonly IBackendCacheService _cache;

    public GetGroupsQueryHandler(IUnitOfWork unitOfWork, IBlobReadLinkService links, IBackendCacheService cache)
    {
        _unitOfWork = unitOfWork;
        _links = links;
        _cache = cache;
    }

    public async Task<ServiceResult<IEnumerable<GroupDto>>> Handle(GetGroupsQuery request, CancellationToken cancellationToken)
    {
        return await _cache.GetOrCreateAsync(
            BackendCacheRules.GroupReads,
            $"list:kurin:{request.KurinKey}",
            async token =>
            {
                var groups = await _unitOfWork.Groups.GetAllAsync(request.KurinKey, token);
                var response = groups.Select(item => item.ToDto(_links)).ToList();
                return new ServiceResult<IEnumerable<GroupDto>>(ResultType.Success, response);
            },
            cancellationToken);
    }
}

/// <summary>
/// Every гурток's probe edition, read for the kurin's settings. The youths' standings are progress
/// data, so the route that serves this is held to whoever may change the kurin.
/// </summary>
public sealed record GetKurinProbeEditionsQuery(Guid KurinKey) : IRequest<ServiceResult<KurinProbeEditionsDto>>;

internal sealed class GetKurinProbeEditionsQueryHandler : IRequestHandler<GetKurinProbeEditionsQuery, ServiceResult<KurinProbeEditionsDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ProbeEditionStandingService _standings;

    public GetKurinProbeEditionsQueryHandler(IUnitOfWork unitOfWork, ProbeEditionStandingService standings)
    {
        _unitOfWork = unitOfWork;
        _standings = standings;
    }

    public async Task<ServiceResult<KurinProbeEditionsDto>> Handle(GetKurinProbeEditionsQuery request, CancellationToken cancellationToken)
    {
        var kurin = await _unitOfWork.Kurins.GetByKeyAsync(request.KurinKey, cancellationToken);
        if (kurin is null)
        {
            return KurinErrors.NotFound<KurinProbeEditionsDto>();
        }

        var groups = await _unitOfWork.Groups.GetAllAsync(kurin.KurinKey, cancellationToken);
        return new ServiceResult<KurinProbeEditionsDto>(ResultType.Success, await _standings.ReadAsync(kurin, groups, cancellationToken));
    }
}

/// <summary>
/// The гуртки the person is in or leads, in every kurin they stand in, with each one's сильветка.
/// Led гуртки are read for every office, курінний's too: the dashboard shows where someone stands,
/// not how far their rights reach. Only for someone who holds an office there: the scope reader
/// also counts a member's own гурток as led, a fallback for authorization that would make every
/// youth a впорядник here.
/// </summary>
public sealed record GetMyGroupsQuery : IRequest<ServiceResult<IReadOnlyList<MyGroupDto>>>;

internal sealed class GetMyGroupsQueryHandler : IRequestHandler<GetMyGroupsQuery, ServiceResult<IReadOnlyList<MyGroupDto>>>
{
    private readonly ICurrentMember _me;
    private readonly IIdentityModule _identity;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBlobReadLinkService _links;
    private readonly ICurrentUserContext _currentUser;
    private readonly IOfficeService _offices;

    public GetMyGroupsQueryHandler(
        ICurrentMember me,
        IOfficeService offices,
        IUnitOfWork unitOfWork,
        IBlobReadLinkService links,
        ICurrentUserContext currentUser,
        IIdentityModule scopeReader)
    {
        _me = me;
        _offices = offices;
        _identity = scopeReader;
        _unitOfWork = unitOfWork;
        _links = links;
        _currentUser = currentUser;
    }

    public async Task<ServiceResult<IReadOnlyList<MyGroupDto>>> Handle(GetMyGroupsQuery request, CancellationToken cancellationToken)
    {
        var me = await _me.ReadMemberAsync(cancellationToken);
        if (me is null)
        {
            return KurinErrors.NoMember<IReadOnlyList<MyGroupDto>>();
        }

        var rows = new List<MyGroupDto>();
        foreach (var membership in me.Memberships)
        {
            var holdsOffice = (await _offices.GetForAccountInKurinAsync(me.UserKey, membership.KurinKey, cancellationToken)).Count > 0;
            var led = holdsOffice
                ? (await _identity.GetLedGroupKeysAsync(me.UserKey, membership.KurinKey, cancellationToken)).ToHashSet()
                : new HashSet<Guid>();
            if (led.Count == 0 && membership.GroupKey is null)
            {
                continue;
            }

            var kurin = MyKurinRefDto.Of(membership, _currentUser.KurinKey);
            var groups = await _unitOfWork.Groups.GetAllAsync(membership.KurinKey, cancellationToken);
            rows.AddRange(groups
                .Where(g => g.GroupKey == membership.GroupKey || led.Contains(g.GroupKey))
                .OrderBy(g => g.GroupKey == membership.GroupKey ? 0 : 1)
                .ThenBy(g => g.Name)
                .Select(g => new MyGroupDto
                {
                    GroupKey = g.GroupKey,
                    Kurin = kurin,
                    Name = g.Name,
                    SilhouetteUrl = _links.For(g.SilhouetteBlobName),
                    IsOwn = g.GroupKey == membership.GroupKey,
                    IsLed = led.Contains(g.GroupKey)
                }));
        }

        return new ServiceResult<IReadOnlyList<MyGroupDto>>(ResultType.Success, rows);
    }
}

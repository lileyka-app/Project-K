using MediatR;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Enums.ProbesAndBadgesModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.ThirdProbe;

/// <summary>The «Третя проба» tab of a person: their file, projects and вмілості.</summary>
public sealed record GetThirdProbeQuery(Guid MemberKey, string ProbeId) : IRequest<ServiceResult<ThirdProbeDto>>;

internal sealed class GetThirdProbeQueryHandler : IRequestHandler<GetThirdProbeQuery, ServiceResult<ThirdProbeDto>>
{
    private readonly IThirdProbeService _reader;

    public GetThirdProbeQueryHandler(IThirdProbeService reader)
    {
        _reader = reader;
    }

    public async Task<ServiceResult<ThirdProbeDto>> Handle(GetThirdProbeQuery request, CancellationToken cancellationToken) =>
        new(ResultType.Success, await _reader.ReadAsync(request.MemberKey, request.ProbeId.Trim(), cancellationToken));
}

/// <summary>
/// The kurin's third-probers for the referent of the third probe and their own tool: everyone whose
/// third probe has a file or whose second probe is closed, with the stages and how far the
/// requirements are. Only people whose probe the caller may sign are listed.
/// </summary>
public sealed record GetThirdProbersQuery(Guid KurinKey) : IRequest<ServiceResult<IReadOnlyList<ThirdProberStatusDto>>>;

internal sealed class GetThirdProbersQueryHandler
    : IRequestHandler<GetThirdProbersQuery, ServiceResult<IReadOnlyList<ThirdProberStatusDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IKurinModule _kurin;
    private readonly IMemberProbeSequenceService _line;
    private readonly IProbesAndBadgesAccessService _access;

    public GetThirdProbersQueryHandler(IUnitOfWork unitOfWork, IKurinModule memberships, IMemberProbeSequenceService line, IProbesAndBadgesAccessService access)
    {
        _unitOfWork = unitOfWork;
        _kurin = memberships;
        _line = line;
        _access = access;
    }

    public async Task<ServiceResult<IReadOnlyList<ThirdProberStatusDto>>> Handle(GetThirdProbersQuery request, CancellationToken cancellationToken)
    {
        var people = await _kurin.GetMembersInKurinAsync(request.KurinKey, cancellationToken);
        var keys = people.Select(person => person.MemberKey).ToList();
        var files = (await _unitOfWork.ProbeProjects.GetFilesForMembersAsync(keys, cancellationToken))
            .GroupBy(file => (file.MemberKey, file.ProbeId))
            .ToDictionary(group => group.Key, group => group.First());
        var projects = await _unitOfWork.ProbeProjects.GetProjectsForMembersAsync(keys, cancellationToken);
        var progress = (await _unitOfWork.ProbeProgresses.GetByMemberKeysAsync(keys, cancellationToken)).ToList();
        var badges = (await _unitOfWork.BadgeProgresses.GetByMemberKeysAsync(keys, cancellationToken))
            .Where(badge => badge.Status == BadgeProgressStatus.Confirmed)
            .ToList();

        var result = new List<ThirdProberStatusDto>();
        foreach (var person in people.OrderBy(p => p.Person.LastName).ThenBy(p => p.Person.FirstName))
        {
            var line = await _line.ForMemberAsync(person.MemberKey, cancellationToken);
            var place = line.ToList().FindIndex(probe => probe.Order == ProbeProjectRules.ProbeOrder);
            if (place < 0)
            {
                continue;
            }

            var probeId = line[place].Id;
            files.TryGetValue((person.MemberKey, probeId), out var file);
            var previous = place > 0
                ? progress.FirstOrDefault(p => p.MemberKey == person.MemberKey && p.ProbeId == line[place - 1].Id)
                : null;
            var previousClosedAt = previous?.CompletedAtUtc ?? previous?.VerifiedAtUtc;
            if (file is null && previousClosedAt is null)
            {
                continue;
            }

            if (!await _access.CanSignAsync(person.MemberKey, cancellationToken))
            {
                continue;
            }

            var opened = file?.OpenedOn ?? (previousClosedAt is { } at ? DateOnly.FromDateTime(at) : null);
            var own = projects.Where(p => p.MemberKey == person.MemberKey && p.ProbeId == probeId && !p.IsSpare).ToList();
            result.Add(new ThirdProberStatusDto(
                person.MemberKey,
                person.Person.FirstName,
                person.Person.LastName,
                probeId,
                ThirdProbeService.Stages(file),
                own.Count,
                own.Count(p => p.CompletedAtUtc is not null),
                badges.Count(badge => badge.MemberKey == person.MemberKey
                                      && opened is { } from && badge.ReviewedAtUtc is { } confirmed && DateOnly.FromDateTime(confirmed) >= from),
                ProbeProjectRules.HasCamp(file?.CampKind, file?.CampName),
                !string.IsNullOrWhiteSpace(file?.Resume),
                file?.ReflectionConfirmedAtUtc is not null));
        }

        return new ServiceResult<IReadOnlyList<ThirdProberStatusDto>>(ResultType.Success, result);
    }
}

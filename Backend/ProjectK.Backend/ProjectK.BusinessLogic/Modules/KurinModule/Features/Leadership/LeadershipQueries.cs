using MediatR;
using ProjectK.BusinessLogic.Modules.KurinModule.Rules;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.KurinModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Leadership;

public sealed record GetKurinKvMembersQuery(Guid kurinKey) : IRequest<ServiceResult<IEnumerable<MemberLookupDto>>>;

internal sealed class GetKurinKvMembersQueryHandler : IRequestHandler<GetKurinKvMembersQuery, ServiceResult<IEnumerable<MemberLookupDto>>>
{
    private readonly IUnitOfWork _uow;
    private readonly IBlobReadLinkService _links;
    public GetKurinKvMembersQueryHandler(IUnitOfWork uow, IBlobReadLinkService links)
    {
        _uow = uow;
        _links = links;
    }

    public async Task<ServiceResult<IEnumerable<MemberLookupDto>>> Handle(GetKurinKvMembersQuery request, CancellationToken cancellationToken)
    {
        // One row per КВ seat, then every виховник not seated, named by the office each counts as.
        var kvMembers = MentorOfficeRules.KvWithMentors(
            await _uow.Leaderships.GetOfficeHoldersAsync(request.kurinKey, LeadershipType.KV, cancellationToken),
            await _uow.MentorAssignments.GetActiveMentorsInKurinAsync(request.kurinKey, cancellationToken))
            .Select(holder => holder.ToLookupDto())
            .ToList();

        return new ServiceResult<IEnumerable<MemberLookupDto>>(ResultType.Success, kvMembers.WithPhotoLinks(_links));
    }
}

public sealed class GetLeadershipByKeyQuery : IRequest<ServiceResult<LeadershipDto>>
{
    public Guid LeadershipKey { get; }
    public GetLeadershipByKeyQuery(Guid leadershipKey)
    {
        LeadershipKey = leadershipKey;
    }
}

internal sealed class GetLeadershipByKeyQueryHandler : IRequestHandler<GetLeadershipByKeyQuery, ServiceResult<LeadershipDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMemberModule _members;
    public GetLeadershipByKeyQueryHandler(IUnitOfWork unitOfWork, IMemberModule members)
    {
        _unitOfWork = unitOfWork;
        _members = members;
    }

    public async Task<ServiceResult<LeadershipDto>> Handle(GetLeadershipByKeyQuery request, CancellationToken cancellationToken)
    {
        var leadership = await _unitOfWork.Leaderships.GetByKeyAsync(request.LeadershipKey, cancellationToken);
        if (leadership == null)
        {
            return ServiceResult<LeadershipDto>.Failure(ResultType.NotFound, KurinErrors.LeadershipNotFound, "No such leadership.");
        }
        var response = leadership.ToDto(await _members.GetLookupsAsync(leadership.HolderKeys(), cancellationToken));
        return new ServiceResult<LeadershipDto>(ResultType.Success, response);
    }
}

public sealed class GetLeadershipByTypeQuery : IRequest<ServiceResult<LeadershipDto>>
{
    public LeadershipType LeadershipType { get; }
    public Guid TypeKey { get; }
    public GetLeadershipByTypeQuery(string leadershipType, Guid typeKey)
    {
        LeadershipType = Enum.Parse<LeadershipType>(leadershipType, true);
        TypeKey = typeKey;
    }
}

internal sealed class GetLeadershipByTypeQueryHandler : IRequestHandler<GetLeadershipByTypeQuery, ServiceResult<LeadershipDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMemberModule _members;

    public GetLeadershipByTypeQueryHandler(IUnitOfWork unitOfWork, IMemberModule members)
    {
        _unitOfWork = unitOfWork;
        _members = members;
    }

    public async Task<ServiceResult<LeadershipDto>> Handle(GetLeadershipByTypeQuery request, CancellationToken cancellationToken)
    {
        var leadership = await _unitOfWork.Leaderships.GetAllByTypeAsync(request.LeadershipType, request.TypeKey, cancellationToken);
        var currentLeadership = leadership.Where(l => l.EndDate == null);
        if (leadership.Count() > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(request), "Multiple leaderships found for the given type and key.");
        }
        var current = currentLeadership.FirstOrDefault();
        var leadershipResponse = current?.ToDto(await _members.GetLookupsAsync(current.HolderKeys(), cancellationToken));
        return new ServiceResult<LeadershipDto>(
            ResultType.Success,
            leadershipResponse);
    }
}

public sealed class GetOfficesQuery : IRequest<ServiceResult<IEnumerable<OfficeMemberDto>>>
{
    public Guid LeadershipKey { get; }
    public GetOfficesQuery(Guid leadershipKey)
    {
        LeadershipKey = leadershipKey;
    }
}

internal sealed class GetOfficesQueryHandler : IRequestHandler<GetOfficesQuery, ServiceResult<IEnumerable<OfficeMemberDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMemberModule _members;
    public GetOfficesQueryHandler(IUnitOfWork unitOfWork, IMemberModule members)
    {
        _unitOfWork = unitOfWork;
        _members = members;
    }
    public async Task<ServiceResult<IEnumerable<OfficeMemberDto>>> Handle(GetOfficesQuery request, CancellationToken cancellationToken)
    {
        var histories = await _unitOfWork.Leaderships.GetOfficesAsync(request.LeadershipKey, cancellationToken);
        var people = await _members.GetLookupsAsync(histories.Select(history => history.MemberKey).Distinct().ToArray(), cancellationToken);
        var historyDtos = histories.Select(history => history.ToHolderDto(people)).ToList();
        return new ServiceResult<IEnumerable<OfficeMemberDto>>(ResultType.Success, historyDtos);
    }
}

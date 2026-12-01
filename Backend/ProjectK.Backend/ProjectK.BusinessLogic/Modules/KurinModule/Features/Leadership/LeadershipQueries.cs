using ProjectK.BusinessLogic.Modules.KurinModule.Rules;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Rules.KurinModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Leadership;

public sealed record GetKurinKvMembersQuery(Guid kurinKey) : IRequest<ServiceResult<IEnumerable<MemberLookupDto>>>;

internal sealed class GetKurinKvMembersQueryHandler(
    IUnitOfWork uow,
    IBlobReadLinkService links)
    : IRequestHandler<GetKurinKvMembersQuery, ServiceResult<IEnumerable<MemberLookupDto>>>
{
    public async Task<ServiceResult<IEnumerable<MemberLookupDto>>> Handle(GetKurinKvMembersQuery request, CancellationToken cancellationToken)
    {
        // One row per КВ seat, then every виховник not seated, named by the office each counts as.
        var kvMembers = MentorOfficeRules.KvWithMentors(
            await uow.Leaderships.GetOfficeHoldersAsync(request.kurinKey, LeadershipType.KV, cancellationToken),
            await uow.MentorAssignments.GetActiveMentorsInKurinAsync(request.kurinKey, cancellationToken))
            .Select(holder => holder.ToLookupDto())
            .ToList();

        return new ServiceResult<IEnumerable<MemberLookupDto>>(ResultType.Success, kvMembers.WithPhotoLinks(links));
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

internal sealed class GetLeadershipByKeyQueryHandler(
    IUnitOfWork unitOfWork,
    IMemberModule members)
    : IRequestHandler<GetLeadershipByKeyQuery, ServiceResult<LeadershipDto>>
{
    public async Task<ServiceResult<LeadershipDto>> Handle(GetLeadershipByKeyQuery request, CancellationToken cancellationToken)
    {
        var leadership = await unitOfWork.Leaderships.GetByKeyAsync(request.LeadershipKey, cancellationToken);
        if (leadership == null)
        {
            return ServiceResult<LeadershipDto>.Failure(ResultType.NotFound, KurinErrors.LeadershipNotFound, "No such leadership.");
        }
        var response = leadership.ToDto(await members.GetLookupsAsync(leadership.HolderKeys(), cancellationToken));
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

internal sealed class GetLeadershipByTypeQueryHandler(
    IUnitOfWork unitOfWork,
    IMemberModule members)
    : IRequestHandler<GetLeadershipByTypeQuery, ServiceResult<LeadershipDto>>
{
    public async Task<ServiceResult<LeadershipDto>> Handle(GetLeadershipByTypeQuery request, CancellationToken cancellationToken)
    {
        var leadership = await unitOfWork.Leaderships.GetAllByTypeAsync(request.LeadershipType, request.TypeKey, cancellationToken);
        var currentLeadership = leadership.Where(l => l.EndDate == null);
        if (leadership.Count() > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(request), "Multiple leaderships found for the given type and key.");
        }
        var current = currentLeadership.FirstOrDefault();
        var leadershipResponse = current?.ToDto(await members.GetLookupsAsync(current.HolderKeys(), cancellationToken));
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

internal sealed class GetOfficesQueryHandler(
    IUnitOfWork unitOfWork,
    IMemberModule members)
    : IRequestHandler<GetOfficesQuery, ServiceResult<IEnumerable<OfficeMemberDto>>>
{
    public async Task<ServiceResult<IEnumerable<OfficeMemberDto>>> Handle(GetOfficesQuery request, CancellationToken cancellationToken)
    {
        var histories = await unitOfWork.Leaderships.GetOfficesAsync(request.LeadershipKey, cancellationToken);
        var people = await members.GetLookupsAsync(histories.Select(history => history.MemberKey).Distinct().ToArray(), cancellationToken);
        var historyDtos = histories.Select(history => history.ToHolderDto(people)).ToList();
        return new ServiceResult<IEnumerable<OfficeMemberDto>>(ResultType.Success, historyDtos);
    }
}

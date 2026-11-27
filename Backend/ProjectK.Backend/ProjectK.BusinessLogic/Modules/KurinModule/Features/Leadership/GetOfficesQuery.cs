using MediatR;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Leadership;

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

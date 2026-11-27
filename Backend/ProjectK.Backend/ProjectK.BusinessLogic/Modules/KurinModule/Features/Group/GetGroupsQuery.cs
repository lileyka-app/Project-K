using MediatR;
using ProjectK.BusinessLogic.Shared.Rules;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Group;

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

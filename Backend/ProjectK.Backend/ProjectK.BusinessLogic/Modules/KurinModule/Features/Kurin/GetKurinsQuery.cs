using MediatR;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.BusinessLogic.Shared.Rules;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Kurin;

public sealed class GetKurinsQuery : IRequest<ServiceResult<IEnumerable<KurinDto>>>
{
}

internal sealed class GetKurinsQueryHandler : IRequestHandler<GetKurinsQuery, ServiceResult<IEnumerable<KurinDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBlobReadLinkService _links;
    private readonly IBackendCacheService _cache;
    private readonly IMembershipService _memberships;

    public GetKurinsQueryHandler(IUnitOfWork unitOfWork, IBlobReadLinkService links, IBackendCacheService cache, IMembershipService memberships)
    {
        _unitOfWork = unitOfWork;
        _links = links;
        _cache = cache;
        _memberships = memberships;
    }

    public async Task<ServiceResult<IEnumerable<KurinDto>>> Handle(GetKurinsQuery request, CancellationToken cancellationToken)
    {
        return await _cache.GetOrCreateAsync(
            BackendCacheRules.KurinReads,
            "list",
            async token =>
            {
                var kurins = await _unitOfWork.Kurins.GetAllAsync(token);
                var headcounts = await _memberships.CountCurrentInKurinsAsync(kurins.Select(item => item.KurinKey).ToList(), token);
                var kurinResponses = kurins
                    .Select(item => item.ToDto(_links, headcounts.GetValueOrDefault(item.KurinKey)))
                    .ToList();
                return new ServiceResult<IEnumerable<KurinDto>>(ResultType.Success, kurinResponses);
            },
            cancellationToken);
    }
}

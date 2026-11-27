using MediatR;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Kurin;

/// <summary>The kurin's «Права й видимість», every cell with its default and lock.</summary>
public sealed record GetKurinCapabilitiesQuery(Guid KurinKey) : IRequest<ServiceResult<KurinCapabilitiesDto>>;

internal sealed class GetKurinCapabilitiesQueryHandler : IRequestHandler<GetKurinCapabilitiesQuery, ServiceResult<KurinCapabilitiesDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IIdentityModule _identity;

    public GetKurinCapabilitiesQueryHandler(IUnitOfWork unitOfWork, IIdentityModule policies)
    {
        _unitOfWork = unitOfWork;
        _identity = policies;
    }

    public async Task<ServiceResult<KurinCapabilitiesDto>> Handle(GetKurinCapabilitiesQuery request, CancellationToken cancellationToken)
    {
        if (await _unitOfWork.Kurins.GetByKeyAsync(request.KurinKey, cancellationToken) is null)
        {
            return KurinErrors.NotFound<KurinCapabilitiesDto>();
        }

        var policy = await _identity.GetAsync(request.KurinKey, cancellationToken);
        return new ServiceResult<KurinCapabilitiesDto>(ResultType.Success, policy.ToDto());
    }
}

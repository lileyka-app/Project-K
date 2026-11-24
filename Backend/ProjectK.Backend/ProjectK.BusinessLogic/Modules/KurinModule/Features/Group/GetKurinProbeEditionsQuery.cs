using MediatR;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Group;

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

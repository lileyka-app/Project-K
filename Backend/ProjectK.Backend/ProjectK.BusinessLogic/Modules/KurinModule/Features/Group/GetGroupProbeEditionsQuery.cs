using MediatR;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Group;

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

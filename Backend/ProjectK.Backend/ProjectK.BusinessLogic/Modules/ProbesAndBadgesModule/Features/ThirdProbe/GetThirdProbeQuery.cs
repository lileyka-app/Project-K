using MediatR;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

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

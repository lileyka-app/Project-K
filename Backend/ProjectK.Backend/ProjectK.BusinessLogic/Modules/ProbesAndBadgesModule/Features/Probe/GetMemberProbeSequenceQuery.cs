using MediatR;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Rules;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.Probe;

/// <summary>The probes a member walks, in order: their <see cref="ProbeSequenceRules"/>.</summary>
public sealed record GetMemberProbeSequenceQuery(Guid MemberKey) : IRequest<ServiceResult<IReadOnlyList<ProbeSummaryDto>>>;

internal sealed class GetMemberProbeSequenceQueryHandler
    : IRequestHandler<GetMemberProbeSequenceQuery, ServiceResult<IReadOnlyList<ProbeSummaryDto>>>
{
    private readonly IMemberProbeSequenceService _line;

    public GetMemberProbeSequenceQueryHandler(IMemberProbeSequenceService line)
    {
        _line = line;
    }

    public async Task<ServiceResult<IReadOnlyList<ProbeSummaryDto>>> Handle(GetMemberProbeSequenceQuery request, CancellationToken cancellationToken)
    {
        return new ServiceResult<IReadOnlyList<ProbeSummaryDto>>(
            ResultType.Success,
            await _line.ForMemberAsync(request.MemberKey, cancellationToken));
    }
}

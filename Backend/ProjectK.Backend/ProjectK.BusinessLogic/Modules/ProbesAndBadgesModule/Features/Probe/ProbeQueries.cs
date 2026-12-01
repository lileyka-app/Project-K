using MediatR;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Rules;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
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

public sealed class GetProbeProgressQuery : IRequest<ServiceResult<ProbeProgressDto>>
{
    public GetProbeProgressQuery(Guid memberKey, string probeId)
    {
        MemberKey = memberKey;
        ProbeId = probeId;
    }

    public Guid MemberKey { get; }
    public string ProbeId { get; }
}

internal sealed class GetProbeProgressQueryHandler : IRequestHandler<GetProbeProgressQuery, ServiceResult<ProbeProgressDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IKurinModule _kurin;
    private readonly IKurinJournalRepository _journal;

    public GetProbeProgressQueryHandler(IUnitOfWork unitOfWork, IKurinModule memberships)
    {
        _unitOfWork = unitOfWork;
        _kurin = memberships;
        _journal = unitOfWork.KurinJournal;
    }

    public async Task<ServiceResult<ProbeProgressDto>> Handle(GetProbeProgressQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.ProbeId))
        {
            return ServiceResult<ProbeProgressDto>.Failure(ResultType.BadRequest, ProbesAndBadgesErrors.ProbeIdRequired, "A probe id is required.");
        }

        var memberKurinKey = (await _kurin.FindInYouthKurinAsync(request.MemberKey, cancellationToken))?.KurinKey;
        if (memberKurinKey is null)
        {
            return ServiceResult<ProbeProgressDto>.Failure(ResultType.NotFound, ProbesAndBadgesErrors.MemberNotFound, "Member not found.");
        }

        var progress = await _unitOfWork.ProbeProgresses
            .GetByMemberAndProbeIdAsync(request.MemberKey, request.ProbeId, cancellationToken);

        var pointSignatures = await _unitOfWork.ProbePointProgresses
            .GetByMemberAndProbeAsync(request.MemberKey, request.ProbeId.Trim(), cancellationToken);

        var pointSignatureResponses = pointSignatures
            .OrderBy(x => x.PointId)
            .Select(x => new ProbePointProgressDto(
                x.ProbePointProgressKey,
                x.PointId,
                x.IsSigned,
                x.SignedAtUtc,
                x.SignedByUserKey,
                x.SignedByName,
                x.SignedByRole))
            .ToList();

        if (progress is null)
        {
            var notStarted = ProbeMapping.NotStarted(
                request.MemberKey,
                memberKurinKey.Value,
                request.ProbeId.Trim(),
                pointSignatureResponses);
            return new ServiceResult<ProbeProgressDto>(ResultType.Success, notStarted);
        }

        var journal = await _journal.GetForSubjectsAsync([progress.ProbeProgressKey], cancellationToken);
        return new ServiceResult<ProbeProgressDto>(
            ResultType.Success,
            ProbeMapping.ToDto(progress, journal, pointSignatureResponses));
    }
}

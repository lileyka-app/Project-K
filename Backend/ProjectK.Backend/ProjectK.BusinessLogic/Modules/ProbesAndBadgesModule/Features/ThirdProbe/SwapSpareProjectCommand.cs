using MediatR;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Rules;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;
using ProjectK.Common.Contracts.AuditModule;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Enums.AuditModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.AuditModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.AuditModule;
using ProjectK.Common.Rules.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.ThirdProbe;

/// <summary>
/// Puts the spare project in place of a main one, which becomes the spare. Both stay as written;
/// only which one counts changes.
/// </summary>
public sealed record SwapSpareProjectCommand(Guid MemberKey, string ProbeId, Guid SpareKey, Guid MainKey)
    : IRequest<ServiceResult<ThirdProbeDto>>;

internal sealed class SwapSpareProjectCommandHandler : IRequestHandler<SwapSpareProjectCommand, ServiceResult<ThirdProbeDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IProbesAndBadgesAccessService _access;
    private readonly IAuditModule _audit;
    private readonly IProbeCatalogService _probes;
    private readonly IThirdProbeService _reader;
    private readonly ProbeProjectWriteService _writes;

    public SwapSpareProjectCommandHandler(
        IUnitOfWork unitOfWork,
        IProbesAndBadgesAccessService access,
        IAuditModule audit,
        IProbeCatalogService probes,
        IThirdProbeService reader, ProbeProjectWriteService writes)
    {
        _unitOfWork = unitOfWork;
        _access = access;
        _audit = audit;
        _probes = probes;
        _reader = reader;
        _writes = writes;
    }

    public async Task<ServiceResult<ThirdProbeDto>> Handle(SwapSpareProjectCommand request, CancellationToken cancellationToken)
    {
        var probeId = request.ProbeId.Trim();
        if (await _writes.RefuseAsync<ThirdProbeDto>(request.MemberKey, probeId, cancellationToken) is { } refused)
        {
            return refused;
        }

        var all = await _unitOfWork.ProbeProjects.GetForMemberProbeAsync(request.MemberKey, probeId, cancellationToken);
        var spare = all.FirstOrDefault(p => p.ProbeProjectKey == request.SpareKey && p.IsSpare);
        var main = all.FirstOrDefault(p => p.ProbeProjectKey == request.MainKey && !p.IsSpare);
        if (spare is null || main is null)
        {
            return ServiceResult<ThirdProbeDto>.Failure(ResultType.NotFound, ProbesAndBadgesErrors.ProjectNotFound, "No such project in this probe.");
        }

        var sharedAfter = all.Count(p => p != main && !p.IsSpare && p.IsShared) + (spare.IsShared ? 1 : 0);
        if (sharedAfter > ProbeProjectRules.MaxSharedMainProjects)
        {
            return ProbeProjectWriteRules.Refuse<ThirdProbeDto>(
                ProbesAndBadgesErrors.TooManyShared, $"At most {ProbeProjectRules.MaxSharedMainProjects} of the main projects may be shared.");
        }

        spare.IsSpare = false;
        main.IsSpare = true;

        await _audit.RecordAsync(
            new AuditModel(
                AuditArea.Probe,
                AuditActionRules.Probe.ProjectsSwapped,
                spare.ProbeProjectKey,
                ProgressAuditRules.Probe(_probes.GetGroupedProbeById(probeId), probeId),
                request.MemberKey,
                AuditChangeRules.Of(("project", main.Title, spare.Title))),
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return new ServiceResult<ThirdProbeDto>(ResultType.Success, await _reader.ReadAsync(request.MemberKey, probeId, cancellationToken));
    }
}

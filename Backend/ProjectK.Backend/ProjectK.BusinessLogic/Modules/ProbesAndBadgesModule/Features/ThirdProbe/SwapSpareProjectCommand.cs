using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Rules;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Rules.JournalModule;
using ProjectK.Common.Rules.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.ThirdProbe;

/// <summary>
/// Puts the spare project in place of a main one, which becomes the spare. Both stay as written;
/// only which one counts changes.
/// </summary>
public sealed record SwapSpareProjectCommand(Guid MemberKey, string ProbeId, Guid SpareKey, Guid MainKey)
    : IRequest<ServiceResult<ThirdProbeDto>>;

internal sealed class SwapSpareProjectCommandHandler(
    IUnitOfWork unitOfWork,
    IJournalModule audit,
    IProbeCatalogService probes,
    IThirdProbeService reader,
    ProbeProjectWriteService writes)
    : IRequestHandler<SwapSpareProjectCommand, ServiceResult<ThirdProbeDto>>
{
    public async Task<ServiceResult<ThirdProbeDto>> Handle(SwapSpareProjectCommand request, CancellationToken cancellationToken)
    {
        var probeId = request.ProbeId.Trim();
        if (await writes.RefuseAsync<ThirdProbeDto>(request.MemberKey, probeId, cancellationToken) is { } refused)
        {
            return refused;
        }

        var all = await unitOfWork.ProbeProjects.GetForMemberProbeAsync(request.MemberKey, probeId, cancellationToken);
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

        await audit.RecordAsync(
            new KurinJournalEntryModel(
                JournalArea.Probe,
                JournalActionRules.Probe.ProjectsSwapped,
                spare.ProbeProjectKey,
                ProgressJournalRules.Probe(probes.GetGroupedProbeById(probeId), probeId),
                request.MemberKey,
                JournalChangeRules.Of(("project", main.Title, spare.Title))),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new ServiceResult<ThirdProbeDto>(ResultType.Success, await reader.ReadAsync(request.MemberKey, probeId, cancellationToken));
    }
}

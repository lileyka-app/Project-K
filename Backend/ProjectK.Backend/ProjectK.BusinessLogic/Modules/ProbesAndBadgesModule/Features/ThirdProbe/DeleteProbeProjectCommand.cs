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
/// Removes a project with its pictures, blobs included. A main project that goes leaves its place to
/// the spare, which is what the spare is for — unless the spare is shared and two shared main
/// projects are already there: then it stays the spare.
/// </summary>
public sealed record DeleteProbeProjectCommand(Guid MemberKey, string ProbeId, Guid ProjectKey) : IRequest<ServiceResult<ThirdProbeDto>>;

internal sealed class DeleteProbeProjectCommandHandler(
    IUnitOfWork unitOfWork,
    IPhotoService photos,
    IJournalModule audit,
    IProbeCatalogService probes,
    IThirdProbeService reader,
    ProbeProjectWriteService writes)
    : IRequestHandler<DeleteProbeProjectCommand, ServiceResult<ThirdProbeDto>>
{
    public async Task<ServiceResult<ThirdProbeDto>> Handle(DeleteProbeProjectCommand request, CancellationToken cancellationToken)
    {
        var probeId = request.ProbeId.Trim();
        if (await writes.RefuseAsync<ThirdProbeDto>(request.MemberKey, probeId, cancellationToken) is { } refused)
        {
            return refused;
        }

        var all = await unitOfWork.ProbeProjects.GetForMemberProbeAsync(request.MemberKey, probeId, cancellationToken);
        var project = all.FirstOrDefault(p => p.ProbeProjectKey == request.ProjectKey);
        if (project is null)
        {
            return ServiceResult<ThirdProbeDto>.Failure(ResultType.NotFound, ProbesAndBadgesErrors.ProjectNotFound, "No such project in this probe.");
        }

        var blobs = project.Images.Select(image => image.BlobName).ToList();
        unitOfWork.ProbeProjects.Delete(project, cancellationToken);
        if (!project.IsSpare
            && all.FirstOrDefault(p => p.IsSpare) is { } spare
            && (!spare.IsShared
                || all.Count(p => p != project && !p.IsSpare && p.IsShared) < ProbeProjectRules.MaxSharedMainProjects))
        {
            spare.IsSpare = false;
        }

        await audit.RecordAsync(
            new KurinJournalEntryModel(
                JournalArea.Probe,
                JournalActionRules.Probe.ProjectRemoved,
                project.ProbeProjectKey,
                ProgressJournalRules.Probe(probes.GetGroupedProbeById(probeId), probeId),
                request.MemberKey,
                JournalChangeRules.Removed(("project", project.Title))),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        foreach (var blob in blobs)
        {
            await photos.DeletePhotoAsync(blob, cancellationToken);
        }

        return new ServiceResult<ThirdProbeDto>(ResultType.Success, await reader.ReadAsync(request.MemberKey, probeId, cancellationToken));
    }
}

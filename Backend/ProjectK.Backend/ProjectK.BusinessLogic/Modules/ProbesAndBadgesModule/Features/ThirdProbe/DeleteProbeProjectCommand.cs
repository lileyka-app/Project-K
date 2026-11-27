using MediatR;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.JournalModule;
using ProjectK.Common.Rules.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.ThirdProbe;

/// <summary>
/// Removes a project with its pictures, blobs included. A main project that goes leaves its place to
/// the spare, which is what the spare is for — unless the spare is shared and two shared main
/// projects are already there: then it stays the spare.
/// </summary>
public sealed record DeleteProbeProjectCommand(Guid MemberKey, string ProbeId, Guid ProjectKey) : IRequest<ServiceResult<ThirdProbeDto>>;

internal sealed class DeleteProbeProjectCommandHandler : IRequestHandler<DeleteProbeProjectCommand, ServiceResult<ThirdProbeDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IProbesAndBadgesPermissionService _access;
    private readonly IPhotoService _photos;
    private readonly IJournalModule _audit;
    private readonly IProbeCatalogService _probes;
    private readonly IThirdProbeService _reader;
    private readonly ProbeProjectWriteService _writes;

    public DeleteProbeProjectCommandHandler(
        IUnitOfWork unitOfWork,
        IProbesAndBadgesPermissionService access,
        IPhotoService photos,
        IJournalModule audit,
        IProbeCatalogService probes,
        IThirdProbeService reader, ProbeProjectWriteService writes)
    {
        _unitOfWork = unitOfWork;
        _access = access;
        _photos = photos;
        _audit = audit;
        _probes = probes;
        _reader = reader;
        _writes = writes;
    }

    public async Task<ServiceResult<ThirdProbeDto>> Handle(DeleteProbeProjectCommand request, CancellationToken cancellationToken)
    {
        var probeId = request.ProbeId.Trim();
        if (await _writes.RefuseAsync<ThirdProbeDto>(request.MemberKey, probeId, cancellationToken) is { } refused)
        {
            return refused;
        }

        var all = await _unitOfWork.ProbeProjects.GetForMemberProbeAsync(request.MemberKey, probeId, cancellationToken);
        var project = all.FirstOrDefault(p => p.ProbeProjectKey == request.ProjectKey);
        if (project is null)
        {
            return ServiceResult<ThirdProbeDto>.Failure(ResultType.NotFound, ProbesAndBadgesErrors.ProjectNotFound, "No such project in this probe.");
        }

        var blobs = project.Images.Select(image => image.BlobName).ToList();
        _unitOfWork.ProbeProjects.Delete(project, cancellationToken);
        if (!project.IsSpare
            && all.FirstOrDefault(p => p.IsSpare) is { } spare
            && (!spare.IsShared
                || all.Count(p => p != project && !p.IsSpare && p.IsShared) < ProbeProjectRules.MaxSharedMainProjects))
        {
            spare.IsSpare = false;
        }

        await _audit.RecordAsync(
            new KurinJournalEntryModel(
                JournalArea.Probe,
                JournalActionRules.Probe.ProjectRemoved,
                project.ProbeProjectKey,
                ProgressJournalRules.Probe(_probes.GetGroupedProbeById(probeId), probeId),
                request.MemberKey,
                JournalChangeRules.Removed(("project", project.Title))),
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        foreach (var blob in blobs)
        {
            await _photos.DeletePhotoAsync(blob, cancellationToken);
        }

        return new ServiceResult<ThirdProbeDto>(ResultType.Success, await _reader.ReadAsync(request.MemberKey, probeId, cancellationToken));
    }
}

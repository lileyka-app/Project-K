using MediatR;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.JournalModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.ThirdProbe;

/// <summary>Takes the посвідка off, file included.</summary>
public sealed record DeleteCampCertificateCommand(Guid MemberKey, string ProbeId) : IRequest<ServiceResult<ThirdProbeDto>>;

internal sealed class DeleteCampCertificateCommandHandler
    : CampCertificateHandlerBase, IRequestHandler<DeleteCampCertificateCommand, ServiceResult<ThirdProbeDto>>
{
    private readonly ProbeProjectWriteService _writes;
    public DeleteCampCertificateCommandHandler(
        IUnitOfWork unitOfWork,
        IProbesAndBadgesAccessService access,
        IPhotoService photos,
        IJournalModule audit,
        IProbeCatalogService probes,
        IThirdProbeService reader, ProbeProjectWriteService writes)
        : base(unitOfWork, access, photos, audit, probes, reader)
    {
        _writes = writes;
    }

    public async Task<ServiceResult<ThirdProbeDto>> Handle(DeleteCampCertificateCommand request, CancellationToken cancellationToken)
    {
        var probeId = request.ProbeId.Trim();
        if (await _writes.RefuseAsync<ThirdProbeDto>(request.MemberKey, probeId, cancellationToken) is { } refused)
        {
            return refused;
        }

        var file = await UnitOfWork.ProbeProjects.GetFileAsync(request.MemberKey, probeId, cancellationToken);
        if (file?.CampCertificateBlobName is { } blob)
        {
            file.CampCertificateBlobName = null;
            file.CampCertificateContentType = null;
            file.CampCertificateFileName = null;
            file.CampCertificateBytes = 0;
            await RecordAsync(JournalActionRules.Probe.CertificateRemoved, file, request.MemberKey, probeId, cancellationToken);
            await UnitOfWork.SaveChangesAsync(cancellationToken);
            await Photos.DeletePhotoAsync(blob, cancellationToken);
        }

        return new ServiceResult<ThirdProbeDto>(ResultType.Success, await Reader.ReadAsync(request.MemberKey, probeId, cancellationToken));
    }
}

using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Rules.JournalModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.ThirdProbe;

/// <summary>Takes the посвідка off, file included.</summary>
public sealed record DeleteCampCertificateCommand(Guid MemberKey, string ProbeId) : IRequest<ServiceResult<ThirdProbeDto>>;

internal sealed class DeleteCampCertificateCommandHandler(
    IUnitOfWork unitOfWork,
    IPhotoService photos,
    IThirdProbeService reader,
    ProbeProjectWriteService writes)
    : IRequestHandler<DeleteCampCertificateCommand, ServiceResult<ThirdProbeDto>>
{
    public async Task<ServiceResult<ThirdProbeDto>> Handle(DeleteCampCertificateCommand request, CancellationToken cancellationToken)
    {
        var probeId = request.ProbeId.Trim();
        if (await writes.RefuseAsync<ThirdProbeDto>(request.MemberKey, probeId, cancellationToken) is { } refused)
        {
            return refused;
        }

        var file = await unitOfWork.ProbeProjects.GetFileAsync(request.MemberKey, probeId, cancellationToken);
        if (file?.CampCertificateBlobName is { } blob)
        {
            file.CampCertificateBlobName = null;
            file.CampCertificateContentType = null;
            file.CampCertificateFileName = null;
            file.CampCertificateBytes = 0;
            await writes.RecordCertificateAsync(JournalActionRules.Probe.CertificateRemoved, file, request.MemberKey, probeId, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await photos.DeletePhotoAsync(blob, cancellationToken);
        }

        return new ServiceResult<ThirdProbeDto>(ResultType.Success, await reader.ReadAsync(request.MemberKey, probeId, cancellationToken));
    }
}

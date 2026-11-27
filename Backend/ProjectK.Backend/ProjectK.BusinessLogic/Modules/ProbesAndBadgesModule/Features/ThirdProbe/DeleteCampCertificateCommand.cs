using MediatR;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.JournalModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.ThirdProbe;

/// <summary>Takes the посвідка off, file included.</summary>
public sealed record DeleteCampCertificateCommand(Guid MemberKey, string ProbeId) : IRequest<ServiceResult<ThirdProbeDto>>;

internal sealed class DeleteCampCertificateCommandHandler
    : IRequestHandler<DeleteCampCertificateCommand, ServiceResult<ThirdProbeDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPhotoService _photos;
    private readonly IThirdProbeService _reader;
    private readonly CampCertificateService _certificates;
    private readonly ProbeProjectWriteService _writes;

    public DeleteCampCertificateCommandHandler(
        IUnitOfWork unitOfWork,
        IPhotoService photos,
        IThirdProbeService reader,
        CampCertificateService certificates,
        ProbeProjectWriteService writes)
    {
        _unitOfWork = unitOfWork;
        _photos = photos;
        _reader = reader;
        _certificates = certificates;
        _writes = writes;
    }

    public async Task<ServiceResult<ThirdProbeDto>> Handle(DeleteCampCertificateCommand request, CancellationToken cancellationToken)
    {
        var probeId = request.ProbeId.Trim();
        if (await _writes.RefuseAsync<ThirdProbeDto>(request.MemberKey, probeId, cancellationToken) is { } refused)
        {
            return refused;
        }

        var file = await _unitOfWork.ProbeProjects.GetFileAsync(request.MemberKey, probeId, cancellationToken);
        if (file?.CampCertificateBlobName is { } blob)
        {
            file.CampCertificateBlobName = null;
            file.CampCertificateContentType = null;
            file.CampCertificateFileName = null;
            file.CampCertificateBytes = 0;
            await _certificates.RecordAsync(JournalActionRules.Probe.CertificateRemoved, file, request.MemberKey, probeId, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _photos.DeletePhotoAsync(blob, cancellationToken);
        }

        return new ServiceResult<ThirdProbeDto>(ResultType.Success, await _reader.ReadAsync(request.MemberKey, probeId, cancellationToken));
    }
}

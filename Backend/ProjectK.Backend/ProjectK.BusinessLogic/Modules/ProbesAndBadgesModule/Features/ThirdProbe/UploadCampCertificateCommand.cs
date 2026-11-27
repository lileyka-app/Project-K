using MediatR;
using ProjectK.BusinessLogic.Behaviors;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Rules;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.JournalModule;
using ProjectK.Common.Rules.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.ThirdProbe;

/// <summary>
/// Attaches the camp's посвідка, a picture or a PDF, replacing the one before. A picture is
/// re-encoded like any photo; a PDF is kept only when its bytes say it is one.
/// </summary>
public sealed record UploadCampCertificateCommand(
    Guid MemberKey,
    string ProbeId,
    byte[] Content,
    string FileName,
    bool IsPdf) : IRequest<ServiceResult<ThirdProbeDto>>, ITransactionalRequest;

internal sealed class UploadCampCertificateCommandHandler
    : IRequestHandler<UploadCampCertificateCommand, ServiceResult<ThirdProbeDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPhotoService _photos;
    private readonly IThirdProbeService _reader;
    private readonly CampCertificateService _certificates;
    private readonly ThirdProbeFileService _files;
    private readonly ProbeProjectWriteService _writes;

    public UploadCampCertificateCommandHandler(
        IUnitOfWork unitOfWork,
        IPhotoService photos,
        IThirdProbeService reader,
        CampCertificateService certificates,
        ThirdProbeFileService files,
        ProbeProjectWriteService writes)
    {
        _unitOfWork = unitOfWork;
        _photos = photos;
        _reader = reader;
        _certificates = certificates;
        _files = files;
        _writes = writes;
    }

    public async Task<ServiceResult<ThirdProbeDto>> Handle(UploadCampCertificateCommand request, CancellationToken cancellationToken)
    {
        var probeId = request.ProbeId.Trim();
        if (await _writes.RefuseAsync<ThirdProbeDto>(request.MemberKey, probeId, cancellationToken) is { } refused)
        {
            return refused;
        }

        if (request.Content.LongLength > ProbeProjectRules.MaxCertificateBytes)
        {
            return ProbeProjectWriteRules.Refuse<ThirdProbeDto>(ProbesAndBadgesErrors.CertificateTooLarge, "The посвідка must be 2 MB or smaller.");
        }

        await _unitOfWork.ProbeProjects.LockAsync(request.MemberKey, probeId, cancellationToken);
        var existing = await _unitOfWork.ProbeProjects.GetFileAsync(request.MemberKey, probeId, cancellationToken);
        var storedElsewhere = await _unitOfWork.ProbeProjects.GetStoredBytesAsync(request.MemberKey, probeId, cancellationToken)
                              - (existing?.CampCertificateBytes ?? 0);
        if (storedElsewhere >= ProbeProjectRules.MaxStoredBytes)
        {
            return ProbeProjectWriteRules.StorageFull();
        }

        var context = request.IsPdf ? BlobUploadContextModel.ThirdProbeCertificatePdf : BlobUploadContextModel.ThirdProbeCertificateImage;
        PhotoUploadModel upload;
        try
        {
            upload = await _photos.UploadPhotoAsync(request.Content, request.FileName, context, cancellationToken);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return ProbeProjectWriteRules.Refuse<ThirdProbeDto>(
                ProbesAndBadgesErrors.InvalidCertificate, "The посвідка must be a picture (PNG, JPEG, WebP) or a PDF.");
        }

        if (storedElsewhere + upload.Bytes > ProbeProjectRules.MaxStoredBytes)
        {
            await _photos.DeletePhotoAsync(upload.BlobName, cancellationToken);
            return ProbeProjectWriteRules.StorageFull();
        }

        var file = await _files.GetOrAddAsync(request.MemberKey, probeId, cancellationToken);
        var previous = file.CampCertificateBlobName;
        file.CampCertificateBlobName = upload.BlobName;
        file.CampCertificateContentType = context.ContentType;
        file.CampCertificateBytes = upload.Bytes;
        file.CampCertificateFileName = Path.GetFileName(request.FileName) is { Length: > 0 and <= ProbeProjectRules.MaxShortTextLength } name ? name : null;

        await _certificates.RecordAsync(JournalActionRules.Probe.CertificateAttached, file, request.MemberKey, probeId, cancellationToken);
        if (await _unitOfWork.SaveChangesAsync(cancellationToken) <= 0)
        {
            await _photos.DeletePhotoAsync(upload.BlobName, cancellationToken);
            return ServiceResult<ThirdProbeDto>.Failure(ResultType.InternalServerError, ProbesAndBadgesErrors.NotSaved, "The third probe was not saved.");
        }

        if (previous is not null)
        {
            await _photos.DeletePhotoAsync(previous, cancellationToken);
        }

        return new ServiceResult<ThirdProbeDto>(ResultType.Success, await _reader.ReadAsync(request.MemberKey, probeId, cancellationToken));
    }
}

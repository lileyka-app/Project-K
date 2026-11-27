using MediatR;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Rules;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Entities.ProbesAndBadgesModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Enums.ProbesAndBadgesModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.JournalModule;
using ProjectK.Common.Rules.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.Probe;

public sealed class UpdateProbePointSignatureCommand : IRequest<ServiceResult<ProbeProgressDto>>
{
    public UpdateProbePointSignatureCommand(Guid memberKey, string probeId, string pointId, bool isSigned, string? note)
    {
        MemberKey = memberKey;
        ProbeId = probeId;
        PointId = pointId;
        IsSigned = isSigned;
        Note = note;
    }

    public Guid MemberKey { get; }
    public string ProbeId { get; }
    public string PointId { get; }
    public bool IsSigned { get; }
    public string? Note { get; }
}

internal sealed class UpdateProbePointSignatureCommandHandler : IRequestHandler<UpdateProbePointSignatureCommand, ServiceResult<ProbeProgressDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMembershipDirectory _memberships;
    private readonly ICurrentMember _actors;
    private readonly IJournalModule _audit;
    private readonly IKurinJournalRepository _journal;
    private readonly IProbeCatalogService _probes;
    private readonly IMemberProbeSequenceService _line;

    public UpdateProbePointSignatureCommandHandler(
        IUnitOfWork unitOfWork,
        IMembershipDirectory memberships,
        ICurrentMember actors,
        IJournalModule audit,
        IProbeCatalogService probes,
        IMemberProbeSequenceService line)
    {
        _line = line;
        _unitOfWork = unitOfWork;
        _memberships = memberships;
        _actors = actors;
        _audit = audit;
        _journal = unitOfWork.KurinJournal;
        _probes = probes;
    }

    public async Task<ServiceResult<ProbeProgressDto>> Handle(UpdateProbePointSignatureCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.ProbeId) || string.IsNullOrWhiteSpace(request.PointId))
        {
            return ServiceResult<ProbeProgressDto>.Failure(ResultType.BadRequest, ProbesAndBadgesErrors.ProbePointRequired, "A probe id and a point id are required.");
        }

        var normalizedProbeId = request.ProbeId.Trim();
        var normalizedPointId = request.PointId.Trim();

        var memberKurinKey = (await _memberships.FindInYouthKurinAsync(request.MemberKey, cancellationToken))?.KurinKey;
        if (memberKurinKey is null)
        {
            return ServiceResult<ProbeProgressDto>.Failure(ResultType.NotFound, ProbesAndBadgesErrors.MemberNotFound, "Member not found.");
        }

        var pointProgress = await _unitOfWork.ProbePointProgresses
            .GetByMemberProbePointAsync(request.MemberKey, normalizedProbeId, normalizedPointId, cancellationToken);

        var probeProgress = await _unitOfWork.ProbeProgresses
            .GetByMemberAndProbeIdAsync(request.MemberKey, normalizedProbeId, cancellationToken);

        // The first signature starts a probe, and a probe starts only in its turn.
        if (request.IsSigned
            && (probeProgress is null || probeProgress.Status == ProbeProgressStatus.NotStarted)
            && ProbeStartRules.Of<ProbeProgressDto>(
                await _line.CanStartAsync(request.MemberKey, normalizedProbeId, cancellationToken)) is { } refusal)
        {
            return refusal;
        }

        var actor = await _actors.AuthorAsync(cancellationToken);
        var actorName = actor.Name;
        var now = DateTime.UtcNow;
        var pointUpdateContext = new PointSignatureUpdateContext(
            IsSigned: request.IsSigned,
            MemberKey: request.MemberKey,
            KurinKey: memberKurinKey.Value,
            ProbeId: normalizedProbeId,
            PointId: normalizedPointId,
            TimestampUtc: now,
            ActorUserKey: actor.UserKey,
            ActorRole: actor.Role,
            ActorName: actorName,
            CancellationToken: cancellationToken);

        var pointUpdate = ApplyPointSignatureUpdate(
            pointProgress,
            pointUpdateContext);

        var statusBefore = probeProgress?.Status;
        var probeUpdate = ApplyProbeProgressUpdate(
            probeProgress,
            request.IsSigned,
            pointUpdate.PointWasActuallyUnsigned,
            request.MemberKey,
            memberKurinKey.Value,
            normalizedProbeId,
            cancellationToken);
        probeProgress = probeUpdate.ProbeProgress;

        var hasChanges = pointUpdate.HasChanges || probeUpdate.HasChanges;

        if (hasChanges)
        {
            await RecordAsync(
                request,
                pointUpdate.PointProgress,
                probeProgress,
                statusBefore,
                pointUpdate.HasChanges,
                pointUpdate.PointWasActuallyUnsigned,
                cancellationToken);

            var changes = await _unitOfWork.SaveChangesAsync(cancellationToken);
            if (changes <= 0)
            {
                return ServiceResult<ProbeProgressDto>.Failure(ResultType.InternalServerError, ProbesAndBadgesErrors.NotSaved, "The signature was not saved.");
            }
        }

        var latestPointSignatures = await BuildPointSignatureResponsesAsync(request.MemberKey, normalizedProbeId, cancellationToken);

        if (probeProgress is null)
        {
            var notStarted = ProbeMapping.NotStarted(
                request.MemberKey,
                memberKurinKey.Value,
                normalizedProbeId,
                latestPointSignatures);
            return new ServiceResult<ProbeProgressDto>(ResultType.Success, notStarted);
        }

        var journal = await _journal.GetForSubjectsAsync([probeProgress.ProbeProgressKey], cancellationToken);
        return new ServiceResult<ProbeProgressDto>(
            ResultType.Success,
            ProbeMapping.ToDto(probeProgress, journal, latestPointSignatures));
    }

    /// <summary>
    /// The journal entries of one signature change: the point signed or unsigned, and — when the
    /// unsigned point belonged to a проба already signed off — the проба going back to work, which
    /// the unsign does on its own and nothing else records.
    /// </summary>
    private async Task RecordAsync(
        UpdateProbePointSignatureCommand request,
        ProbePointProgress? pointProgress,
        ProbeProgress? probeProgress,
        ProbeProgressStatus? statusBefore,
        bool pointChanged,
        bool pointWasUnsigned,
        CancellationToken cancellationToken)
    {
        var probeId = request.ProbeId.Trim();
        var pointId = request.PointId.Trim();
        var subjectKey = probeProgress?.ProbeProgressKey ?? pointProgress?.ProbePointProgressKey ?? Guid.Empty;
        var probeLabel = ProgressJournalRules.Probe(_probes.GetGroupedProbeById(probeId), probeId);

        if (pointChanged)
        {
            var pointLabel = ProgressJournalRules.ProbePoint(_probes.GetGroupedProbeById(probeId), pointId);
            await _audit.RecordAsync(
                new KurinJournalEntryModel(
                    JournalArea.Probe,
                    request.IsSigned ? JournalActionRules.Probe.PointSigned : JournalActionRules.Probe.PointUnsigned,
                    subjectKey,
                    probeLabel,
                    request.MemberKey,
                    request.IsSigned
                        ? JournalChangeRules.Added(("point", pointLabel))
                        : JournalChangeRules.Removed(("point", pointLabel)),
                    request.Note),
                cancellationToken);
        }

        if (pointWasUnsigned && statusBefore is { } before && IsCompletedOrVerified(before) && probeProgress is not null)
        {
            await _audit.RecordAsync(
                new KurinJournalEntryModel(
                    JournalArea.Probe,
                    JournalActionRules.Probe.Reopened,
                    subjectKey,
                    probeLabel,
                    request.MemberKey,
                    JournalChangeRules.Of(("status", before, probeProgress.Status))),
                cancellationToken);
        }
    }

    private (ProbePointProgress? PointProgress, bool HasChanges, bool PointWasActuallyUnsigned) ApplyPointSignatureUpdate(
        ProbePointProgress? pointProgress,
        PointSignatureUpdateContext context)
    {
        if (context.IsSigned)
        {
            if (pointProgress is null)
            {
                pointProgress = new ProbePointProgress
                {
                    MemberKey = context.MemberKey,
                    KurinKey = context.KurinKey,
                    ProbeId = context.ProbeId,
                    PointId = context.PointId,
                    IsSigned = true,
                    SignedAtUtc = context.TimestampUtc,
                    SignedByUserKey = context.ActorUserKey,
                    SignedByName = context.ActorName,
                    SignedByRole = context.ActorRole
                };
                _unitOfWork.ProbePointProgresses.Create(pointProgress, context.CancellationToken);
                return (pointProgress, true, false);
            }

            if (!pointProgress.IsSigned)
            {
                pointProgress.IsSigned = true;
                pointProgress.SignedAtUtc = context.TimestampUtc;
                pointProgress.SignedByUserKey = context.ActorUserKey;
                pointProgress.SignedByName = context.ActorName;
                pointProgress.SignedByRole = context.ActorRole;
                _unitOfWork.ProbePointProgresses.Update(pointProgress, context.CancellationToken);
                return (pointProgress, true, false);
            }

            return (pointProgress, false, false);
        }

        if (pointProgress is null || !pointProgress.IsSigned)
        {
            return (pointProgress, false, false);
        }

        pointProgress.IsSigned = false;
        pointProgress.SignedAtUtc = null;
        pointProgress.SignedByUserKey = null;
        pointProgress.SignedByName = null;
        pointProgress.SignedByRole = null;
        _unitOfWork.ProbePointProgresses.Update(pointProgress, context.CancellationToken);

        return (pointProgress, true, true);
    }

    private sealed record PointSignatureUpdateContext(
        bool IsSigned,
        Guid MemberKey,
        Guid KurinKey,
        string ProbeId,
        string PointId,
        DateTime TimestampUtc,
        Guid? ActorUserKey,
        string? ActorRole,
        string? ActorName,
        CancellationToken CancellationToken);

    private (ProbeProgress? ProbeProgress, bool HasChanges) ApplyProbeProgressUpdate(
        ProbeProgress? probeProgress,
        bool isSigned,
        bool pointWasActuallyUnsigned,
        Guid memberKey,
        Guid kurinKey,
        string probeId,
        CancellationToken cancellationToken)
    {
        if (probeProgress is null)
        {
            if (!isSigned)
            {
                return (null, false);
            }

            var createdProbeProgress = new ProbeProgress
            {
                MemberKey = memberKey,
                KurinKey = kurinKey,
                ProbeId = probeId,
                Status = ProbeProgressStatus.InProgress
            };
            _unitOfWork.ProbeProgresses.Create(createdProbeProgress, cancellationToken);
            return (createdProbeProgress, true);
        }

        if (!isSigned && pointWasActuallyUnsigned && IsCompletedOrVerified(probeProgress.Status))
        {
            probeProgress.Status = ProbeProgressStatus.InProgress;
            probeProgress.CompletedAtUtc = null;
            probeProgress.CompletedByUserKey = null;
            probeProgress.CompletedByName = null;
            probeProgress.CompletedByRole = null;
            probeProgress.VerifiedAtUtc = null;
            probeProgress.VerifiedByUserKey = null;
            probeProgress.VerifiedByName = null;
            probeProgress.VerifiedByRole = null;
            return (probeProgress, true);
        }

        if (isSigned && probeProgress.Status == ProbeProgressStatus.NotStarted)
        {
            probeProgress.Status = ProbeProgressStatus.InProgress;
            return (probeProgress, true);
        }

        return (probeProgress, false);
    }

    private static bool IsCompletedOrVerified(ProbeProgressStatus status)
    {
        return status == ProbeProgressStatus.Completed || status == ProbeProgressStatus.Verified;
    }

    private async Task<IReadOnlyCollection<ProbePointProgressDto>> BuildPointSignatureResponsesAsync(
        Guid memberKey,
        string probeId,
        CancellationToken cancellationToken)
    {
        var pointSignatures = await _unitOfWork.ProbePointProgresses
            .GetByMemberAndProbeAsync(memberKey, probeId, cancellationToken);

        return pointSignatures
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
    }

}

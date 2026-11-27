using MediatR;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Rules;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.MemberModule;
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
/// Sets the stages of a person's third probe, as the referent of the third probe tracks them —
/// from Lilejka or from the referent's own tool through the same route. Taken whole: a stage left
/// null is cleared. Setting them is the probe's signing right.
/// </summary>
public sealed record SetThirdProbeStagesCommand(Guid MemberKey, string ProbeId, SetThirdProbeStagesCommand.ThirdProbeStagesInput Stages)
    : IRequest<ServiceResult<ThirdProbeDto>>
{
    /// <summary>The referent's stages, each the day it happened; null where it has not.</summary>
    public sealed record ThirdProbeStagesInput(
        DateOnly? MotivationLetterOn,
        DateOnly? SelfReflectionOn,
        DateOnly? ApplicationSubmittedOn,
        DateOnly? OpenedOn,
        DateOnly? RecommendedOn,
        DateOnly? ClosingSubmittedOn,
        DateOnly? NamedOn,
        DateOnly? FrozenOn,
        DateOnly? ArchivedOn);
}

internal sealed class SetThirdProbeStagesCommandHandler : IRequestHandler<SetThirdProbeStagesCommand, ServiceResult<ThirdProbeDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IProbesAndBadgesAccessService _access;
    private readonly ICurrentMember _actors;
    private readonly IJournalModule _audit;
    private readonly IProbeCatalogService _probes;
    private readonly IThirdProbeService _reader;
    private readonly ThirdProbeFileService _files;
    private readonly ProbeProjectWriteService _writes;

    public SetThirdProbeStagesCommandHandler(
        IUnitOfWork unitOfWork,
        IProbesAndBadgesAccessService access,
        ICurrentMember actors,
        IJournalModule audit,
        IProbeCatalogService probes,
        IThirdProbeService reader,
        ThirdProbeFileService files, ProbeProjectWriteService writes)
    {
        _unitOfWork = unitOfWork;
        _access = access;
        _actors = actors;
        _audit = audit;
        _probes = probes;
        _reader = reader;
        _files = files;
        _writes = writes;
    }

    public async Task<ServiceResult<ThirdProbeDto>> Handle(SetThirdProbeStagesCommand request, CancellationToken cancellationToken)
    {
        var probeId = request.ProbeId.Trim();
        var memberKey = request.MemberKey;
        if (await _writes.RefuseAsync<ThirdProbeDto>(
memberKey, probeId, cancellationToken, access => access.CanSignAsync(memberKey, cancellationToken))
            is { } refused)
        {
            return refused;
        }

        var stages = request.Stages;
        if (OutOfOrder(stages) is { } message)
        {
            return ProbeProjectWriteRules.Refuse<ThirdProbeDto>(ProbesAndBadgesErrors.StagesOutOfOrder, message);
        }

        var file = await _files.GetOrAddAsync(memberKey, probeId, cancellationToken);
        var before = ThirdProbeService.Stages(file);
        var actor = await _actors.AuthorAsync(cancellationToken);
        file.MotivationLetterOn = stages.MotivationLetterOn;
        file.SelfReflectionOn = stages.SelfReflectionOn;
        file.ApplicationSubmittedOn = stages.ApplicationSubmittedOn;
        file.OpenedOn = stages.OpenedOn;
        file.RecommendedOn = stages.RecommendedOn;
        file.ClosingSubmittedOn = stages.ClosingSubmittedOn;
        file.NamedOn = stages.NamedOn;
        file.FrozenOn = stages.FrozenOn;
        file.ArchivedOn = stages.ArchivedOn;
        file.StagesUpdatedAtUtc = DateTime.UtcNow;
        file.StagesUpdatedByName = actor.Name;

        await _audit.RecordAsync(
            new KurinJournalEntryModel(
                JournalArea.Probe,
                JournalActionRules.Probe.StagesChanged,
                file.ThirdProbeFileKey,
                ProgressJournalRules.Probe(_probes.GetGroupedProbeById(probeId), probeId),
                memberKey,
                JournalChangeRules.Of(
                    ("motivationLetter", before.MotivationLetterOn, stages.MotivationLetterOn),
                    ("selfReflection", before.SelfReflectionOn, stages.SelfReflectionOn),
                    ("applicationSubmitted", before.ApplicationSubmittedOn, stages.ApplicationSubmittedOn),
                    ("opened", before.OpenedOn, stages.OpenedOn),
                    ("recommended", before.RecommendedOn, stages.RecommendedOn),
                    ("closingSubmitted", before.ClosingSubmittedOn, stages.ClosingSubmittedOn),
                    ("named", before.NamedOn, stages.NamedOn),
                    ("frozen", before.FrozenOn, stages.FrozenOn),
                    ("archived", before.ArchivedOn, stages.ArchivedOn))),
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return new ServiceResult<ThirdProbeDto>(ResultType.Success, await _reader.ReadAsync(memberKey, probeId, cancellationToken));
    }

    /// <summary>
    /// The closing path runs in order after the opening: the старшина recommends, the probe is
    /// submitted for closing, it is named. The opening steps are not ordered among themselves (a
    /// 16-year-old writes no motivation letter at all). Freezing and the archive stand aside from
    /// the path: a probe is frozen once it is open, and archived at any time (a person who leaves or
    /// ages out) — but only one that never reached the naming.
    /// </summary>
    private static string? OutOfOrder(SetThirdProbeStagesCommand.ThirdProbeStagesInput stages)
    {
        if (MissingOrBefore(stages.RecommendedOn, stages.OpenedOn))
        {
            return "The probe cannot be recommended before it was opened.";
        }

        if (stages.ClosingSubmittedOn is { } submitted && (stages.RecommendedOn is not { } recommended || submitted < recommended))
        {
            return "The probe is submitted for closing after it is recommended.";
        }

        if (stages.NamedOn is { } named && (stages.ClosingSubmittedOn is not { } sent || named < sent))
        {
            return "Naming comes after the probe is submitted for closing.";
        }

        if (MissingOrBefore(stages.FrozenOn, stages.OpenedOn))
        {
            return "The probe cannot be frozen before it was opened.";
        }

        if (stages.NamedOn is not null && stages.ArchivedOn is not null)
        {
            return "A named probe is not archived: the archive is for a probe that never reached the naming.";
        }

        return null;
    }

    /// <summary>A day set without the one it follows, or earlier than it.</summary>
    private static bool MissingOrBefore(DateOnly? day, DateOnly? floor) => day is { } d && (floor is not { } f || d < f);
}

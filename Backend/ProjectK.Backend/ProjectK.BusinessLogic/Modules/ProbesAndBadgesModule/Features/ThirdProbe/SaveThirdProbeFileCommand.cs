using MediatR;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Rules;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Enums.ProbesAndBadgesModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.JournalModule;
using ProjectK.Common.Rules.ProbesAndBadgesModule;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.ThirdProbe;

/// <summary>
/// Writes the third-probe file. A confirmed reflection whose date or partner changes loses its
/// confirmation: what was confirmed is no longer what is written.
/// </summary>
public sealed record SaveThirdProbeFileCommand(Guid MemberKey, string ProbeId, SaveThirdProbeFileCommand.ThirdProbeFileInput Input)
    : IRequest<ServiceResult<ThirdProbeDto>>
{
    /// <summary>
    /// What the person writes into their third-probe file. The confirmation of the reflection and the
    /// stages are not here: leaders set those.
    /// </summary>
    public sealed record ThirdProbeFileInput(
        string? MentorZvyazkovyi,
        string? MentorVporiadnyk,
        string? MentorReferent,
        DateOnly? ReflectionOn,
        string? ReflectionWith,
        ThirdProbeCampKind? CampKind,
        string? CampName,
        DateOnly? CampFrom,
        DateOnly? CampTo,
        string? PhysicalBadgeId,
        string? Resume);
}

internal sealed class SaveThirdProbeFileCommandHandler : IRequestHandler<SaveThirdProbeFileCommand, ServiceResult<ThirdProbeDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IProbesAndBadgesAccessService _access;
    private readonly ICurrentMember _actors;
    private readonly IJournalModule _audit;
    private readonly IProbeCatalogService _probes;
    private readonly IThirdProbeService _reader;
    private readonly ThirdProbeFileService _files;
    private readonly ProbeProjectWriteService _writes;

    public SaveThirdProbeFileCommandHandler(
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

    public async Task<ServiceResult<ThirdProbeDto>> Handle(SaveThirdProbeFileCommand request, CancellationToken cancellationToken)
    {
        var probeId = request.ProbeId.Trim();
        if (await _writes.RefuseAsync<ThirdProbeDto>(request.MemberKey, probeId, cancellationToken) is { } refused)
        {
            return refused;
        }

        var input = Normalize(request.Input);
        if (Invalid(input) is { } invalid)
        {
            return ProbeProjectWriteRules.Refuse<ThirdProbeDto>(invalid.Code, invalid.Message);
        }

        if (input.PhysicalBadgeId is { } badgeId && !await HoldsAsync(request.MemberKey, badgeId, cancellationToken))
        {
            return ProbeProjectWriteRules.Refuse<ThirdProbeDto>(ProbesAndBadgesErrors.BadgeNotHeld, "The вмілість must be one the person holds, confirmed.");
        }

        var file = await _files.GetOrAddAsync(request.MemberKey, probeId, cancellationToken);
        if (file.ReflectionOn != input.ReflectionOn || file.ReflectionWith != input.ReflectionWith)
        {
            file.ReflectionConfirmedAtUtc = null;
            file.ReflectionConfirmedByUserKey = null;
            file.ReflectionConfirmedByName = null;
        }

        var actor = await _actors.AuthorAsync(cancellationToken);
        file.MentorZvyazkovyi = input.MentorZvyazkovyi;
        file.MentorVporiadnyk = input.MentorVporiadnyk;
        file.MentorReferent = input.MentorReferent;
        file.ReflectionOn = input.ReflectionOn;
        file.ReflectionWith = input.ReflectionWith;
        file.CampKind = input.CampKind;
        file.CampName = input.CampName;
        file.CampFrom = input.CampFrom;
        file.CampTo = input.CampTo;
        file.PhysicalBadgeId = input.PhysicalBadgeId;
        file.Resume = input.Resume!;
        file.UpdatedDate = DateTime.UtcNow;
        file.UpdatedByUserKey = actor.UserKey;
        file.UpdatedByName = actor.Name;

        await _audit.RecordAsync(
            new KurinJournalEntryModel(
                JournalArea.Probe,
                JournalActionRules.Probe.FileEdited,
                file.ThirdProbeFileKey,
                ProgressJournalRules.Probe(_probes.GetGroupedProbeById(probeId), probeId),
                request.MemberKey),
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return new ServiceResult<ThirdProbeDto>(ResultType.Success, await _reader.ReadAsync(request.MemberKey, probeId, cancellationToken));
    }

    private async Task<bool> HoldsAsync(Guid memberKey, string badgeId, CancellationToken cancellationToken)
    {
        var progress = await _unitOfWork.BadgeProgresses.GetByMemberAndBadgeIdAsync(memberKey, badgeId, cancellationToken);
        return progress?.Status == BadgeProgressStatus.Confirmed;
    }

    private static SaveThirdProbeFileCommand.ThirdProbeFileInput Normalize(SaveThirdProbeFileCommand.ThirdProbeFileInput input) => input with
    {
        MentorZvyazkovyi = TextRules.TrimOrNull(input.MentorZvyazkovyi),
        MentorVporiadnyk = TextRules.TrimOrNull(input.MentorVporiadnyk),
        MentorReferent = TextRules.TrimOrNull(input.MentorReferent),
        ReflectionWith = TextRules.TrimOrNull(input.ReflectionWith),
        CampName = TextRules.TrimOrNull(input.CampName),
        PhysicalBadgeId = TextRules.TrimOrNull(input.PhysicalBadgeId),
        Resume = input.Resume?.Trim() ?? string.Empty
    };

    private static (string Code, string Message)? Invalid(SaveThirdProbeFileCommand.ThirdProbeFileInput input)
    {
        const int shortText = ProbeProjectRules.MaxShortTextLength;
        if (new[] { input.MentorZvyazkovyi, input.MentorVporiadnyk, input.MentorReferent, input.ReflectionWith, input.CampName }
            .Any(text => text?.Length > shortText))
        {
            return (ProbesAndBadgesErrors.FieldTooLong, $"Short fields hold at most {shortText} characters.");
        }

        if (input.Resume!.Length > ProbeProjectRules.MaxResumeLength)
        {
            return (ProbesAndBadgesErrors.DescriptionTooLong, $"The résumé holds at most {ProbeProjectRules.MaxResumeLength} characters.");
        }

        // The résumé carries no pictures: there is nowhere to upload them to.
        if (ProbeProjectMarkdownRules.ImageKeys(input.Resume) is not { Count: 0 })
        {
            return (ProbesAndBadgesErrors.ForeignImage, "The résumé holds text only.");
        }

        if (input.CampKind is { } kind && !Enum.IsDefined(kind))
        {
            return (ProbesAndBadgesErrors.UnknownCampKind, "Unknown camp kind.");
        }

        if (input.CampFrom is { } from && input.CampTo is { } to && to < from)
        {
            return (ProbesAndBadgesErrors.EndsBeforeStart, "A camp cannot end before it starts.");
        }

        return null;
    }
}

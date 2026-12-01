using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Rules;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Rules.JournalModule;
using ProjectK.Common.Rules.ProbesAndBadgesModule;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.ThirdProbe;

/// <summary>
/// Confirms or takes back one part of the third probe. Confirming is the kurin's
/// <see cref="Common.Enums.IdentityModule.KurinCapability.SignProbe"/>, taking back its
/// <see cref="Common.Enums.IdentityModule.KurinCapability.UnsignProbe"/>, the same pair
/// that signs and unsigns probe points.
/// </summary>
public sealed record SignThirdProbeCommand(
    Guid MemberKey,
    string ProbeId,
    SignThirdProbeCommand.ThirdProbeSignPart Part,
    bool Sign,
    Guid? ProjectKey = null,
    string? Comment = null) : IRequest<ServiceResult<ThirdProbeDto>>
{
    /// <summary>What a leader confirms on the third probe, besides the probe's points.</summary>
    public enum ThirdProbeSignPart
    {
        /// <summary>The reflection with the Звʼязковий took place. (The camp has no confirmation: the край counts it, not Lilejka.)</summary>
        Reflection,

        /// <summary>«Дозвіл»: the project may go ahead.</summary>
        ProjectApproval,

        /// <summary>«Успішно виконав»: the project is done, with the commandant's comment.</summary>
        ProjectCompletion
    }
}

internal sealed class SignThirdProbeCommandHandler(
    IUnitOfWork unitOfWork,
    ICurrentMember actors,
    IJournalModule audit,
    IProbeCatalogService probes,
    IThirdProbeService reader,
    ProbeProjectWriteService writes)
    : IRequestHandler<SignThirdProbeCommand, ServiceResult<ThirdProbeDto>>
{
    public async Task<ServiceResult<ThirdProbeDto>> Handle(SignThirdProbeCommand request, CancellationToken cancellationToken)
    {
        var probeId = request.ProbeId.Trim();
        var memberKey = request.MemberKey;
        if (await writes.RefuseAsync<ThirdProbeDto>(
memberKey, probeId, cancellationToken, access => request.Sign ? access.CanSignAsync(memberKey, cancellationToken) : access.CanUnsignAsync(memberKey, cancellationToken))
            is { } refused)
        {
            return refused;
        }

        var comment = TextRules.TrimOrNull(request.Comment);
        if (comment?.Length > ProbeProjectRules.MaxCommentLength)
        {
            return ProbeProjectWriteRules.Refuse<ThirdProbeDto>(ProbesAndBadgesErrors.FieldTooLong, $"A comment holds at most {ProbeProjectRules.MaxCommentLength} characters.");
        }

        var actor = await actors.AuthorAsync(cancellationToken);
        var at = request.Sign ? DateTime.UtcNow : (DateTime?)null;
        var by = request.Sign ? actor.UserKey : null;
        var name = request.Sign ? actor.Name : null;
        Guid subjectKey;
        string subject;

        if (request.Part == SignThirdProbeCommand.ThirdProbeSignPart.Reflection)
        {
            var file = await unitOfWork.ProbeProjects.GetFileAsync(memberKey, probeId, cancellationToken);
            if (request.Sign && file?.ReflectionOn is null)
            {
                return ProbeProjectWriteRules.Refuse<ThirdProbeDto>(ProbesAndBadgesErrors.NothingToConfirm, "Write down when the reflection took place first.");
            }

            if (file is not null)
            {
                (file.ReflectionConfirmedAtUtc, file.ReflectionConfirmedByUserKey, file.ReflectionConfirmedByName) = (at, by, name);
            }

            subjectKey = file?.ThirdProbeFileKey ?? Guid.Empty;
            subject = "reflection";
        }
        else
        {
            var project = request.ProjectKey is { } key ? await unitOfWork.ProbeProjects.GetWithImagesAsync(key, cancellationToken) : null;
            if (project is null || project.MemberKey != memberKey || project.ProbeId != probeId)
            {
                return ServiceResult<ThirdProbeDto>.Failure(ResultType.NotFound, ProbesAndBadgesErrors.ProjectNotFound, "No such project in this probe.");
            }

            if (request.Part == SignThirdProbeCommand.ThirdProbeSignPart.ProjectApproval)
            {
                (project.ApprovedAtUtc, project.ApprovedByUserKey, project.ApprovedByName) = (at, by, name);
            }
            else
            {
                (project.CompletedAtUtc, project.CompletedByUserKey, project.CompletedByName) = (at, by, name);
                project.CommandantComment = request.Sign ? comment : null;
            }

            subjectKey = project.ProbeProjectKey;
            subject = project.Title;
        }

        await audit.RecordAsync(
            new KurinJournalEntryModel(
                JournalArea.Probe,
                JournalActionRules.Probe.ThirdProbe(request.Part.ToString(), request.Sign),
                subjectKey,
                ProgressJournalRules.Probe(probes.GetGroupedProbeById(probeId), probeId),
                memberKey,
                request.Sign ? JournalChangeRules.Added((Field(request.Part), subject)) : JournalChangeRules.Removed((Field(request.Part), subject)),
                comment),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new ServiceResult<ThirdProbeDto>(ResultType.Success, await reader.ReadAsync(memberKey, probeId, cancellationToken));
    }

    private static string Field(SignThirdProbeCommand.ThirdProbeSignPart part) => part == SignThirdProbeCommand.ThirdProbeSignPart.Reflection ? "reflection" : "project";
}

using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.ThirdProbe;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Entities.ProbesAndBadgesModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.ProbesAndBadgesModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Rules.ProbesAndBadgesModule;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;

/// <summary>
/// Builds the «Третя проба» tab for the viewer. Every write answers with it too, so the clients
/// keep one picture of the probe and never stitch partial answers together.
/// </summary>
internal interface IThirdProbeService
{
    Task<ThirdProbeDto> ReadAsync(Guid memberKey, string probeId, CancellationToken cancellationToken = default);
}

internal sealed class ThirdProbeService(
    IUnitOfWork unitOfWork,
    IProbesAndBadgesAccessService access,
    IMemberProbeSequenceService memberProbeSequenceService,
    IBadgeCatalogService badges,
    IBlobReadLinkService links,
    IMemberModule members)
    : IThirdProbeService
{
    private readonly IMemberProbeSequenceService _line = memberProbeSequenceService;

    public async Task<ThirdProbeDto> ReadAsync(Guid memberKey, string probeId, CancellationToken cancellationToken = default)
    {
        var line = await _line.ForMemberAsync(memberKey, cancellationToken);
        var place = line.ToList().FindIndex(probe => probe.Order == ProbeProjectRules.ProbeOrder && probe.Id == probeId);
        if (place < 0)
        {
            return new ThirdProbeDto(false, false, false, false, null, [], [], ThirdProbeMapping.Limits);
        }

        var file = await unitOfWork.ProbeProjects.GetFileAsync(memberKey, probeId, cancellationToken);
        var projects = await unitOfWork.ProbeProjects.GetForMemberProbeAsync(memberKey, probeId, cancellationToken);
        var previousClosedOn = place > 0 ? await ClosedOnAsync(memberKey, line[place - 1].Id, cancellationToken) : null;
        var openedOn = file?.OpenedOn ?? previousClosedOn;
        var stored = await unitOfWork.ProbeProjects.GetStoredBytesAsync(memberKey, probeId, cancellationToken);

        var canSign = await access.CanSignAsync(memberKey, cancellationToken);
        var canEdit = canSign || await access.CanEditAsync(memberKey, cancellationToken);
        var canUnsign = await access.CanUnsignAsync(memberKey, cancellationToken);

        return new ThirdProbeDto(
            true,
            canEdit,
            canSign,
            canUnsign,
            ToResponse(file, openedOn, file?.OpenedOn is null && openedOn is not null, stored),
            projects
                .OrderBy(project => project.IsSpare)
                .ThenBy(project => project.CreatedDate)
                .Select(project => ThirdProbeMapping.ToDto(project, links))
                .ToList(),
            await BadgesAsync(memberKey, openedOn, cancellationToken),
            ThirdProbeMapping.Limits,
            canEdit ? await MentorOptionsAsync(memberKey, cancellationToken) : null);
    }

    private async Task<ThirdProbeMentorOptionsDto> MentorOptionsAsync(Guid memberKey, CancellationToken cancellationToken)
    {
        var zvyazkovyi = new OfficeModel(LeadershipType.KV, OfficeRole.Zvyazkovyi);
        var zvyazkovi = new List<string>();
        var ownGroup = new List<string>();
        var kurinWide = new List<string>();
        foreach (var membership in await unitOfWork.Memberships.GetActiveForMemberAsync(memberKey, cancellationToken))
        {
            zvyazkovi.AddRange((await unitOfWork.Leaderships.GetOfficeHoldersAsync(membership.KurinKey, LeadershipType.KV, cancellationToken))
                .Where(holder => holder.Office == zvyazkovyi && holder.MemberKey != memberKey)
                .Select(holder => NameRules.FirstLast(holder.FirstName, holder.LastName)));

            foreach (var assignment in (await unitOfWork.MentorAssignments.GetByKurinKeyAsync(membership.KurinKey, cancellationToken))
                         .Where(assignment => assignment.RevokedAtUtc is null))
            {
                var mentor = await members.FindByAccountAsync(assignment.MentorUserKey, cancellationToken);
                if (mentor is null || mentor.MemberKey == memberKey)
                {
                    continue;
                }

                (assignment.GroupKey == membership.GroupKey ? ownGroup : kurinWide).Add(mentor.FullName);
            }
        }

        static IReadOnlyList<string> Names(IEnumerable<string> names) =>
            names.Where(name => name.Length > 0).Distinct(StringComparer.Ordinal).ToList();

        return new ThirdProbeMentorOptionsDto(Names(zvyazkovi), Names(ownGroup.Concat(kurinWide.OrderBy(name => name, StringComparer.Ordinal))));
    }

    private async Task<DateOnly?> ClosedOnAsync(Guid memberKey, string probeId, CancellationToken cancellationToken)
    {
        var progress = await unitOfWork.ProbeProgresses.GetByMemberAndProbeIdAsync(memberKey, probeId, cancellationToken);
        var closedAt = progress?.CompletedAtUtc ?? progress?.VerifiedAtUtc;
        return closedAt is { } at ? DateOnly.FromDateTime(at) : null;
    }

    private async Task<IReadOnlyList<ThirdProbeBadgeDto>> BadgesAsync(Guid memberKey, DateOnly? openedOn, CancellationToken cancellationToken)
    {
        var held = await unitOfWork.BadgeProgresses.GetByMemberKeyAsync(memberKey, cancellationToken);
        return held
            .Where(progress => progress.Status == BadgeProgressStatus.Confirmed)
            .OrderByDescending(progress => progress.ReviewedAtUtc)
            .Select(progress =>
            {
                var badge = badges.GetBadgeById(progress.BadgeId);
                var during = openedOn is { } opened
                             && progress.ReviewedAtUtc is { } at
                             && DateOnly.FromDateTime(at) >= opened;
                return new ThirdProbeBadgeDto(
                    progress.BadgeId,
                    badge?.Title is { Length: > 0 } title ? title : progress.BadgeId,
                    badge?.ImagePath,
                    badge?.Specialization,
                    progress.ReviewedAtUtc,
                    during);
            })
            .ToList();
    }

    private ThirdProbeFileDto ToResponse(ThirdProbeFile? file, DateOnly? openedOn, bool derived, long stored) => new(
        openedOn,
        derived,
        file?.MentorZvyazkovyi,
        file?.MentorVporiadnyk,
        file?.MentorReferent,
        file?.ReflectionOn,
        file?.ReflectionWith,
        file?.ReflectionConfirmedAtUtc,
        file?.ReflectionConfirmedByName,
        file?.CampKind,
        file?.CampName,
        file?.CampFrom,
        file?.CampTo,
        file?.CampCertificateBlobName is { } blob
            ? new ThirdProbeCertificateDto(links.For(blob)!, file.CampCertificateContentType ?? "image/jpeg", file.CampCertificateFileName)
            : null,
        file?.PhysicalBadgeId,
        file?.Resume ?? string.Empty,
        Stages(file),
        stored,
        file?.UpdatedDate,
        file?.UpdatedByName);

    internal static ThirdProbeStagesDto Stages(ThirdProbeFile? file) => new(
        file?.MotivationLetterOn,
        file?.SelfReflectionOn,
        file?.ApplicationSubmittedOn,
        file?.OpenedOn,
        file?.RecommendedOn,
        file?.ClosingSubmittedOn,
        file?.NamedOn,
        file?.FrozenOn,
        file?.ArchivedOn,
        file?.StagesUpdatedAtUtc,
        file?.StagesUpdatedByName);
}

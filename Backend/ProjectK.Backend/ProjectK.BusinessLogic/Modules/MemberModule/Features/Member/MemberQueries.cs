using MediatR;
using ProjectK.BusinessLogic.Modules.MemberModule.Rules;
using ProjectK.BusinessLogic.Modules.MemberModule.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.MemberModule;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.MemberModule.Features.Member;

/// <summary>What the caller may do to one member under the kurin's policy, level by level.</summary>
public sealed record GetMemberAbilitiesQuery(Guid MemberKey) : IRequest<ServiceResult<MemberAbilitiesDto>>;

internal sealed class GetMemberAbilitiesQueryHandler : IRequestHandler<GetMemberAbilitiesQuery, ServiceResult<MemberAbilitiesDto>>
{
    private static readonly (KurinCapability Capability, int Level)[] WarningLevels =
    [
        (KurinCapability.GiveWarning1, 1), (KurinCapability.GiveWarning2, 2), (KurinCapability.GiveWarning3, 3)
    ];

    private static readonly (KurinCapability Capability, int Level)[] AwardLevels =
    [
        (KurinCapability.ConfirmAward1, 1), (KurinCapability.ConfirmAward2, 2),
        (KurinCapability.ConfirmAward3, 3), (KurinCapability.ConfirmAward4, 4)
    ];

    private readonly IIdentityModule _identity;

    public GetMemberAbilitiesQueryHandler(IIdentityModule access)
    {
        _identity = access;
    }

    public async Task<ServiceResult<MemberAbilitiesDto>> Handle(GetMemberAbilitiesQuery request, CancellationToken cancellationToken)
    {
        var reachable = await _identity.ReachableCapabilitiesAsync(ResourceType.Member, request.MemberKey, cancellationToken);

        var give = Levels(WarningLevels, reachable);
        var dues = await _identity.CheckAccessAsync(ResourceType.GroupDues, ResourceAction.Read, ResourceType.Member, request.MemberKey, cancellationToken);

        // The issuer may take back what they gave while they could still give it, so anyone who may
        // give some level may cancel at least their own.
        var cancel = reachable.Contains(KurinCapability.CancelWarning) ? WarningCancelAbility.Any
            : give.Count > 0 ? WarningCancelAbility.OwnIssued
            : WarningCancelAbility.None;

        return new ServiceResult<MemberAbilitiesDto>(
            ResultType.Success,
            new MemberAbilitiesDto(
                new WarningAbilitiesDto(give, cancel),
                new AwardAbilitiesDto(Levels(AwardLevels, reachable), reachable.Contains(KurinCapability.RemoveAward)),
                new ProbeAbilitiesDto(reachable.Contains(KurinCapability.SignProbe), reachable.Contains(KurinCapability.UnsignProbe)),
                new BadgeAbilitiesDto(reachable.Contains(KurinCapability.ReviewBadge)),
                reachable.Contains(KurinCapability.ReadJournal),
                dues.IsAllowed));
    }

    private static IReadOnlyList<int> Levels(
        (KurinCapability Capability, int Level)[] levels,
        IReadOnlySet<KurinCapability> reachable) =>
        levels.Where(level => reachable.Contains(level.Capability)).Select(level => level.Level).ToList();
}

public sealed class GetMemberByKeyQuery : IRequest<ServiceResult<MemberDto>>
{
    public Guid MemberKey { get; set; }
    public GetMemberByKeyQuery(Guid memberKey)
    {
        MemberKey = memberKey;
    }
}

internal sealed class GetMemberByKeyQueryHandler : IRequestHandler<GetMemberByKeyQuery, ServiceResult<MemberDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBlobReadLinkService _links;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IIdentityModule _identity;
    private readonly IMembershipRepository _memberships;
    private readonly IMentorAssignmentRepository _mentorAssignments;
    private readonly IKurinModule _kurin;
    private readonly TimeProvider _time;

    public GetMemberByKeyQueryHandler(
        IBlobReadLinkService links,
        ICurrentUserContext currentUserContext,
        IIdentityModule fieldAccess,
        IUnitOfWork kurinData,
        IKurinModule tagVisibility,
        TimeProvider time)
    {
        _time = time;
        _kurin = tagVisibility;
        _unitOfWork = kurinData;
        _links = links;
        _currentUserContext = currentUserContext;
        _identity = fieldAccess;
        _memberships = kurinData.Memberships;
        _mentorAssignments = kurinData.MentorAssignments;
    }

    public async Task<ServiceResult<MemberDto>> Handle(GetMemberByKeyQuery request, CancellationToken cancellationToken)
    {
        var member = await _unitOfWork.Members.GetByKeyAsync(request.MemberKey, cancellationToken);
        if (member is null)
        {
            return ServiceResult<MemberDto>.Failure(ResultType.NotFound, MemberErrors.MemberNotFound, "No such member.");
        }

        var placement = await _memberships.GetActiveForMemberAsync(request.MemberKey, cancellationToken);
        var here = placement.FirstOrDefault(m => m.KurinKey == _currentUserContext.KurinKey)
            ?? placement.FirstOrDefault();

        var offices = await _kurin.GetHeldByMemberAsync(member.MemberKey, cancellationToken);
        var memberResponse = member.ToDto(_links, offices);
        memberResponse.KurinKey = here?.KurinKey ?? Guid.Empty;
        memberResponse.GroupKey = here?.GroupKey ?? Guid.Empty;

        // The улад as seen in this kurin: a confirmed senior ступінь outweighs it, else its гілка decides.
        var branchHere = here is null
            ? null
            : (await _kurin.GetForMemberAsync(member.MemberKey, cancellationToken))
                .FirstOrDefault(m => m.IsCurrent && m.KurinKey == here.KurinKey)?.Branch;
        memberResponse.Ulad = UladRules.Of(PlastLevelHistoryRules.CountingLevels(member.PlastLevelHistory, member.LatestPlastLevel), branchHere);
        memberResponse.IsAdult = SeniorStandingRules.IsAdult(member.DateOfBirth, DateOnly.FromDateTime(_time.GetUtcNow().UtcDateTime));

        // Assignments are kept per account, so a person without one runs no гурток.
        if (here is not null && member.UserKey.HasValue)
        {
            memberResponse.MentoredGroups = [.. await _mentorAssignments
                .GetActiveGroupsAsync(member.UserKey.Value, here.KurinKey, cancellationToken)];
            memberResponse.MentoredGroupNames = [.. memberResponse.MentoredGroups.Select(g => g.Name)];
        }

        memberResponse.MaskFor(await _identity.ForViewerAsync(cancellationToken), here?.GroupKey);
        if (here is not null)
        {
            await _kurin.FillAsync(here.KurinKey, [memberResponse], cancellationToken);
        }

        // Whether the invitation is still waiting is for whoever may act on it: the people who may edit them.
        if (member.UserKey.HasValue
            && (await _identity.CheckAccessAsync(ResourceType.Member, ResourceAction.Update, member.MemberKey, cancellationToken)).IsAllowed)
        {
            memberResponse.AccountStatus = (await _identity.FindAsync(member.UserKey.Value, cancellationToken))?.Status;
        }

        return new ServiceResult<MemberDto>(ResultType.Success, memberResponse);
    }
}

/// <summary>
/// Opens a person's box. <paramref name="Include"/> names the folders to read; empty means the
/// index alone — what is in there, without any of it.
/// </summary>
public sealed record GetMemberDossierQuery(
    Guid MemberKey,
    IReadOnlyCollection<string> Include) : IRequest<ServiceResult<MemberDossierDto>>;

/// <summary>
/// Composes the dossier. Everything the member module owns is read once, from the person's own
/// record; the two folders that belong to other modules — where they have belonged, and what they
/// have earned — are asked for through those modules' contracts and never joined to. That is the
/// whole point of the shape: the same composition works when those modules answer over a network.
/// </summary>
internal sealed class GetMemberDossierQueryHandler
    : IRequestHandler<GetMemberDossierQuery, ServiceResult<MemberDossierDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IKurinModule _kurin;
    private readonly IProbesAndBadgesModule _progress;
    private readonly IBlobReadLinkService _links;
    private readonly IIdentityModule _identity;
    private readonly ICurrentUserContext _currentUser;

    public GetMemberDossierQueryHandler(
        IUnitOfWork unitOfWork,
        IKurinModule memberships,
        IProbesAndBadgesModule progress,
        IBlobReadLinkService links,
        IIdentityModule fieldAccess,
        ICurrentUserContext currentUser)
    {
        _unitOfWork = unitOfWork;
        _kurin = memberships;
        _progress = progress;
        _links = links;
        _identity = fieldAccess;
        _currentUser = currentUser;
    }

    public async Task<ServiceResult<MemberDossierDto>> Handle(
        GetMemberDossierQuery request,
        CancellationToken cancellationToken)
    {
        if (request.MemberKey == Guid.Empty)
        {
            return ServiceResult<MemberDossierDto>.Failure(
                ResultType.BadRequest,
                MemberErrors.MemberKeyRequired,
                "MemberKey cannot be empty.");
        }

        var unknown = request.Include
            .Where(folder => !MemberDossierFolderRules.Exists(folder))
            .ToList();

        if (unknown.Count > 0)
        {
            return ServiceResult<MemberDossierDto>.Failure(
                ResultType.BadRequest,
                MemberErrors.UnknownDossierFolder,
                $"No such folder: {string.Join(", ", unknown)}. Known folders: {string.Join(", ", MemberDossierFolderRules.All)}.");
        }

        var person = await _unitOfWork.Members.GetByKeyAsync(request.MemberKey, cancellationToken);
        if (person is null)
        {
            return ServiceResult<MemberDossierDto>.Failure(ResultType.NotFound, MemberErrors.MemberNotFound, "No such member.");
        }

        // The person's own record already carries everything the member module keeps about them,
        // and mapping it reuses the profile's own photo and history mapping rather than repeating it.
        var offices = await _kurin.GetHeldByMemberAsync(person.MemberKey, cancellationToken);
        var mapped = person.ToDto(_links, offices);

        var wants = new HashSet<string>(request.Include, StringComparer.OrdinalIgnoreCase);

        var memberships = wants.Contains(MemberDossierFolderRules.Memberships)
            ? await _kurin.GetForMemberAsync(request.MemberKey, cancellationToken)
            : null;

        var mask = await _identity.ForViewerAsync(cancellationToken);
        var isSelf = mask.IsSelf(person.UserKey);
        // Where they stand is read only when it can change the answer.
        var showsBirthDate = mask.Shows(MemberDataGroup.BirthDate, person.UserKey, null)
            || mask.Shows(MemberDataGroup.BirthDate, person.UserKey, await GroupHereAsync(person.MemberKey, memberships, cancellationToken));

        var progress = wants.Contains(MemberDossierFolderRules.Progress)
            ? await _progress.GetForMemberAsync(request.MemberKey, cancellationToken)
            : null;

        // A folder that was read is counted from what came back; one that was not is counted by
        // the module that holds it, so the index costs nothing beyond two counts.
        var membershipCount = memberships?.Count
            ?? await _kurin.CountForMemberAsync(request.MemberKey, cancellationToken);
        var progressCount = progress?.Count
            ?? await _progress.CountForMemberAsync(request.MemberKey, cancellationToken);

        return new ServiceResult<MemberDossierDto>(
            ResultType.Success,
            new MemberDossierDto(
                Profile: new MemberDossierProfileDto(
                    person.MemberKey,
                    isSelf ? person.PublicId : null,
                    person.UserKey,
                    person.FirstName,
                    person.MiddleName,
                    person.LastName,
                    showsBirthDate ? person.DateOfBirth : null,
                    mapped.ProfilePhotoUrl,
                    mapped.LatestPlastLevel,
                    person.ProfileVerificationStatus,
                    person.ProfileVerifiedAtUtc),
                Folders:
                [
                    new(MemberDossierFolderRules.Memberships, membershipCount),
                    new(MemberDossierFolderRules.Offices, mapped.LeadershipHistories.Count),
                    new(MemberDossierFolderRules.Levels, mapped.PlastLevelHistories.Count),
                    new(MemberDossierFolderRules.Awards, mapped.Awards.Count),
                    new(MemberDossierFolderRules.Warnings, mapped.Warnings.Count),
                    new(MemberDossierFolderRules.Progress, progressCount)
                ],
                Memberships: memberships?.Select(m => m.InLineOf(LevelsOf(person))).ToList(),
                Offices: wants.Contains(MemberDossierFolderRules.Offices)
                    ? [.. mapped.LeadershipHistories]
                    : null,
                Levels: wants.Contains(MemberDossierFolderRules.Levels)
                    ? [.. mapped.PlastLevelHistories]
                    : null,
                Awards: wants.Contains(MemberDossierFolderRules.Awards)
                    ? [.. mapped.Awards]
                    : null,
                Warnings: wants.Contains(MemberDossierFolderRules.Warnings)
                    ? [.. mapped.Warnings]
                    : null,
                Progress: progress));
    }

    /// <summary>Every ступінь that counts and the latest one, which an older record may hold alone.</summary>
    private static List<PlastLevel> LevelsOf(ProjectK.Common.Entities.MemberModule.Member person)
    {
        var levels = person.PlastLevelHistory.Where(h => !h.AwaitsConfirmation).Select(h => h.PlastLevel).ToList();
        if (person.LatestPlastLevel is { } latest)
        {
            levels.Add(latest);
        }

        return levels;
    }

    /// <summary>The гурток the person is placed in within the caller's kurin, which the mask is measured against.</summary>
    private async Task<Guid?> GroupHereAsync(
        Guid memberKey,
        IReadOnlyCollection<MembershipDto>? memberships,
        CancellationToken cancellationToken)
    {
        memberships ??= await _kurin.GetForMemberAsync(memberKey, cancellationToken);
        return memberships.FirstOrDefault(m => m.IsCurrent && m.KurinKey == _currentUser.KurinKey)?.GroupKey;
    }
}

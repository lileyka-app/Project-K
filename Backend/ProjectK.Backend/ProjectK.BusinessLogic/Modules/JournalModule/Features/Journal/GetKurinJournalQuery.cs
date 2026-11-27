using MediatR;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.JournalModule;
using ProjectK.Common.Entities.JournalModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.ProbesAndBadgesModule;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.JournalModule.Features.Journal;

/// <summary>
/// A page of the kurin's journal, as far as the kurin lets the caller read it, newest first. The
/// period runs from <see cref="FromUtc"/> inclusive to <see cref="ToUtc"/> exclusive.
/// </summary>
public sealed record GetKurinJournalQuery(
    Guid KurinKey,
    JournalArea? Area,
    Guid? MemberKey,
    Guid? ActorUserKey,
    DateTime? FromUtc,
    DateTime? ToUtc,
    int Skip,
    int Take) : IRequest<ServiceResult<KurinJournalPageDto>>
{
    /// <summary>The largest page.</summary>
    public const int MaxTake = 50;
}

internal sealed class GetKurinJournalQueryHandler : IRequestHandler<GetKurinJournalQuery, ServiceResult<KurinJournalPageDto>>
{
    private readonly ICurrentUserContext _currentUser;
    private readonly ICurrentPermissions _permissions;
    private readonly IResourceScopeReader _scopeReader;
    private readonly ICurrentMember _currentMember;
    private readonly IKurinJournalRepository _journal;
    private readonly IProbesAndBadgesModule _probesAndBadges;

    public GetKurinJournalQueryHandler(
        ICurrentUserContext currentUser,
        ICurrentPermissions permissions,
        IUnitOfWork unitOfWork,
        ICurrentMember currentMember,
        IProbesAndBadgesModule probesAndBadges,
        IResourceScopeReader scopeReader)
    {
        _currentUser = currentUser;
        _permissions = permissions;
        _scopeReader = scopeReader;
        _currentMember = currentMember;
        _journal = unitOfWork.KurinJournal;
        _probesAndBadges = probesAndBadges;
    }

    public async Task<ServiceResult<KurinJournalPageDto>> Handle(GetKurinJournalQuery request, CancellationToken cancellationToken)
    {
        // The reach is the policy of the kurin the token acts in; it says nothing about another one.
        if (_currentUser.KurinKey != request.KurinKey)
        {
            return ServiceResult<KurinJournalPageDto>.Failure(
                ResultType.Forbidden,
                JournalErrors.JournalOutsideKurin,
                "The journal can only be read in the kurin the session acts in.");
        }

        var reach = await _permissions.GetCapabilityScopeAsync(KurinCapability.ReadJournal, cancellationToken);
        if (reach == CapabilityScope.None)
        {
            return ServiceResult<KurinJournalPageDto>.Failure(
                ResultType.Forbidden,
                JournalErrors.JournalReadNotAllowed,
                "The kurin's policy does not let you read the journal.");
        }

        JournalVisibilityModel? visibility = null;
        if (reach == CapabilityScope.OwnGroup)
        {
            if (_currentUser.UserId is not { } userKey)
            {
                return ServiceResult<KurinJournalPageDto>.Failure(ResultType.Unauthorized, JournalErrors.Unauthorized, "The session has no user.");
            }

            var ledGroups = await _scopeReader.GetLedGroupKeysAsync(userKey, request.KurinKey, cancellationToken);
            var self = await _currentMember.FindAsync(cancellationToken);
            visibility = new JournalVisibilityModel(ledGroups, self?.MemberKey);
        }

        var take = PagingRules.Take(request.Take, GetKurinJournalQuery.MaxTake);
        var filter = new KurinJournalFilterModel(
            request.KurinKey,
            request.Area,
            request.MemberKey,
            request.ActorUserKey,
            request.FromUtc,
            request.ToUtc,
            visibility);

        // One more than the page, to learn whether another follows without counting them all.
        var entries = await _journal.ReadAsync(filter, PagingRules.Skip(request.Skip), take + 1, cancellationToken);

        return new ServiceResult<KurinJournalPageDto>(
            ResultType.Success,
            new KurinJournalPageDto(
                entries.Take(take).Select(entry => entry.ToDto(Label(entry))).ToList(),
                entries.Count > take));
    }

    // History folded in from the old probe and badge trails carries the catalogue id, not the title.
    private string Label(KurinJournalEntry entry) => entry.Area switch
    {
        JournalArea.Probe => ProgressJournalRules.Probe(_probesAndBadges.GetGroupedProbeById(entry.SubjectLabel), entry.SubjectLabel),
        JournalArea.Badge => ProgressJournalRules.Badge(_probesAndBadges.GetBadgeById(entry.SubjectLabel), entry.SubjectLabel),
        _ => entry.SubjectLabel
    };
}

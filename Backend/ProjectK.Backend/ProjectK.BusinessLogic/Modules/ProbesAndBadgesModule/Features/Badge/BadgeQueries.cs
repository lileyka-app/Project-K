using MediatR;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.NotificationsModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.ProbesAndBadgesModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.Badge;

public sealed class GetBadgeProgressesQuery : IRequest<ServiceResult<IEnumerable<BadgeProgressDto>>>
{
    public GetBadgeProgressesQuery(Guid memberKey)
    {
        MemberKey = memberKey;
    }

    public Guid MemberKey { get; }
}

internal sealed class GetBadgeProgressesQueryHandler : IRequestHandler<GetBadgeProgressesQuery, ServiceResult<IEnumerable<BadgeProgressDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMemberModule _members;
    private readonly IKurinJournalRepository _journal;

    public GetBadgeProgressesQueryHandler(IUnitOfWork unitOfWork, IMemberModule members)
    {
        _unitOfWork = unitOfWork;
        _members = members;
        _journal = unitOfWork.KurinJournal;
    }

    public async Task<ServiceResult<IEnumerable<BadgeProgressDto>>> Handle(GetBadgeProgressesQuery request, CancellationToken cancellationToken)
    {
        if (!await _members.ExistsAsync(request.MemberKey, cancellationToken))
        {
            return ServiceResult<IEnumerable<BadgeProgressDto>>.Failure(ResultType.NotFound, ProbesAndBadgesErrors.MemberNotFound, "Member not found.");
        }

        var progresses = (await _unitOfWork.BadgeProgresses.GetByMemberKeyAsync(request.MemberKey, cancellationToken)).ToList();
        var journal = (await _journal.GetForSubjectsAsync(progresses.Select(x => x.BadgeProgressKey).ToList(), cancellationToken))
            .ToLookup(entry => entry.SubjectKey);
        var response = progresses
            .OrderByDescending(x => x.UpdatedDate)
            .Select(x => BadgeMapping.ToDto(x, journal[x.BadgeProgressKey]))
            .ToList();

        return new ServiceResult<IEnumerable<BadgeProgressDto>>(ResultType.Success, response);
    }
}

public sealed record GetBadgeReviewQueueQuery(Guid KurinKey) : IRequest<ServiceResult<IEnumerable<BadgeProgressDto>>>;

internal sealed class GetBadgeReviewQueueQueryHandler : IRequestHandler<GetBadgeReviewQueueQuery, ServiceResult<IEnumerable<BadgeProgressDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IKurinModule _kurin;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IBlobReadLinkService _links;
    private readonly IIdentityModule _identity;
    private readonly IKurinJournalRepository _journal;

    public GetBadgeReviewQueueQueryHandler(
        IUnitOfWork unitOfWork,
        IKurinModule memberships,
        ICurrentUserContext currentUserContext,
        IBlobReadLinkService links,
        IIdentityModule permissions)
    {
        _unitOfWork = unitOfWork;
        _kurin = memberships;
        _currentUserContext = currentUserContext;
        _links = links;
        _identity = permissions;
        _journal = unitOfWork.KurinJournal;
    }

    public async Task<ServiceResult<IEnumerable<BadgeProgressDto>>> Handle(GetBadgeReviewQueueQuery request, CancellationToken cancellationToken)
    {
        // Whose вмілості are in the queue is how far the kurin lets this person review them.
        var reach = await _identity.GetCapabilityScopeAsync(KurinCapability.ReviewBadge, cancellationToken);
        if (reach == CapabilityScope.None)
        {
            return ServiceResult<IEnumerable<BadgeProgressDto>>.Failure(
                ResultType.Forbidden,
                ProbesAndBadgesErrors.BadgeReviewNotAllowed,
                "The kurin's policy does not let you review badges.");
        }

        IEnumerable<Guid>? allowedGroupKeys = null;
        if (reach == CapabilityScope.OwnGroup)
        {
            if (_currentUserContext.UserId == null)
            {
                return ServiceResult<IEnumerable<BadgeProgressDto>>.Failure(ResultType.Unauthorized, ProbesAndBadgesErrors.Unauthorized, "No one is signed in.");
            }
            allowedGroupKeys = await _identity.GetLedGroupKeysAsync(_currentUserContext.UserId.Value, request.KurinKey, cancellationToken);
        }

        var membersInKurin = await _kurin.GetMembersInKurinAsync(request.KurinKey, cancellationToken);
        var membersDict = membersInKurin.ToDictionary(m => m.MemberKey);

        var filteredMembers = allowedGroupKeys != null
            ? membersDict.Values.Where(m => m.GroupKey.HasValue && allowedGroupKeys.Contains(m.GroupKey.Value))
            : membersDict.Values;

        var memberKeys = filteredMembers.Select(m => m.MemberKey).ToList();

        var progresses = await _unitOfWork.BadgeProgresses.GetByMemberKeysAsync(memberKeys, cancellationToken);

        var submitted = progresses.Where(p => p.Status == BadgeProgressStatus.Submitted).ToList();
        var journal = (await _journal.GetForSubjectsAsync(submitted.Select(p => p.BadgeProgressKey).ToList(), cancellationToken))
            .ToLookup(entry => entry.SubjectKey);

        var allProgresses = submitted
            .Select(p => BadgeMapping.ToDto(p, journal[p.BadgeProgressKey], membersDict[p.MemberKey].Person, _links.For(membersDict[p.MemberKey].Person.ProfilePhotoBlobName)))
            .OrderByDescending(p => p.SubmittedAtUtc)
            .ToList();

        return new ServiceResult<IEnumerable<BadgeProgressDto>>(ResultType.Success, allProgresses.AsEnumerable());
    }
}

using MediatR;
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
using ProjectK.Common.Events.ProbesAndBadgesModule;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.JournalModule;
using ProjectK.Common.Rules.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.Badge;

public sealed class SubmitBadgeProgressCommand : IRequest<ServiceResult<BadgeProgressDto>>
{
    public SubmitBadgeProgressCommand(Guid memberKey, string badgeId, string? note)
    {
        MemberKey = memberKey;
        BadgeId = badgeId;
        Note = note;
    }

    public Guid MemberKey { get; }
    public string BadgeId { get; }
    public string? Note { get; }
}

internal sealed class SubmitBadgeProgressCommandHandler : IRequestHandler<SubmitBadgeProgressCommand, ServiceResult<BadgeProgressDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMemberModule _members;
    private readonly IMembershipDirectory _memberships;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IDomainEventPublisher _events;
    private readonly IKurinCatalogService _kurinCatalog;
    private readonly IJournalModule _audit;
    private readonly IKurinJournalRepository _journal;
    private readonly IBadgeCatalogService _badges;

    public SubmitBadgeProgressCommandHandler(
        IUnitOfWork unitOfWork,
        IMemberModule members,
        IMembershipDirectory memberships,
        ICurrentUserContext currentUserContext,
        IDomainEventPublisher events,
        IKurinCatalogService kurinCatalog,
        IJournalModule audit,
        IBadgeCatalogService badges)
    {
        _unitOfWork = unitOfWork;
        _members = members;
        _memberships = memberships;
        _currentUserContext = currentUserContext;
        _events = events;
        _kurinCatalog = kurinCatalog;
        _audit = audit;
        _journal = unitOfWork.KurinJournal;
        _badges = badges;
    }

    public async Task<ServiceResult<BadgeProgressDto>> Handle(SubmitBadgeProgressCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.BadgeId))
        {
            return ServiceResult<BadgeProgressDto>.Failure(ResultType.BadRequest, ProbesAndBadgesErrors.BadgeIdRequired, "A badge id is required.");
        }

        // Someone who stands nowhere is still found, placed in an empty kurin: their вмілість goes on
        // being theirs, and a new one is turned away as not offered rather than as nobody's.
        var member = await _memberships.FindInYouthKurinAsync(request.MemberKey, cancellationToken)
            ?? (await _members.FindAsync(request.MemberKey, cancellationToken) is { } person
                ? new KurinMemberModel(person, Guid.Empty, null)
                : null);
        if (member is null)
        {
            return ServiceResult<BadgeProgressDto>.Failure(ResultType.NotFound, ProbesAndBadgesErrors.MemberNotFound, "Member not found.");
        }

        var progress = await _unitOfWork.BadgeProgresses
            .GetByMemberAndBadgeIdAsync(request.MemberKey, request.BadgeId, cancellationToken);

        if (progress?.Status == BadgeProgressStatus.Confirmed)
        {
            return ServiceResult<BadgeProgressDto>.Failure(ResultType.Conflict, ProbesAndBadgesErrors.BadgeAlreadyConfirmed, "The badge is already confirmed.");
        }

        if (progress?.Status == BadgeProgressStatus.Submitted)
        {
            return await RespondAsync(progress, cancellationToken);
        }

        // Only a new start is held to the kurin's catalogue: a вмілість already in work stays the
        // member's even after the край's profile stops offering it.
        if (progress is null && !await IsOfferedAsync(member.KurinKey, request.BadgeId.Trim(), cancellationToken))
        {
            return ServiceResult<BadgeProgressDto>.Failure(ResultType.BadRequest, ProbesAndBadgesErrors.BadgeNotOffered, "The kurin's край does not offer this badge.");
        }

        var now = DateTime.UtcNow;
        var previousStatus = progress?.Status;

        if (progress is null)
        {
            progress = new BadgeProgress
            {
                MemberKey = request.MemberKey,
                KurinKey = member.KurinKey,
                BadgeId = request.BadgeId.Trim(),
                Status = BadgeProgressStatus.Submitted,
                SubmittedAtUtc = now,
                ReviewNote = request.Note
            };

            _unitOfWork.BadgeProgresses.Create(progress, cancellationToken);
        }
        else
        {
            progress.Status = BadgeProgressStatus.Submitted;
            progress.SubmittedAtUtc = now;
            progress.ReviewedAtUtc = null;
            progress.ReviewedByUserKey = null;
            progress.ReviewedByName = null;
            progress.ReviewedByRole = null;
            progress.ReviewNote = request.Note;
        }

        await _audit.RecordAsync(
            new KurinJournalEntryModel(
                JournalArea.Badge,
                previousStatus is null ? JournalActionRules.Badge.Submitted : JournalActionRules.Badge.Resubmitted,
                progress.BadgeProgressKey,
                ProgressJournalRules.Badge(_badges.GetBadgeById(progress.BadgeId), progress.BadgeId),
                request.MemberKey,
                JournalChangeRules.Of(("status", previousStatus, progress.Status)),
                request.Note),
            cancellationToken);

        var changes = await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (changes <= 0)
        {
            return ServiceResult<BadgeProgressDto>.Failure(ResultType.InternalServerError, ProbesAndBadgesErrors.NotSaved, "The badge was not saved.");
        }

        await PublishSubmittedAsync(member, progress, cancellationToken);

        return await RespondAsync(progress, cancellationToken);
    }

    private async Task<ServiceResult<BadgeProgressDto>> RespondAsync(BadgeProgress progress, CancellationToken cancellationToken)
    {
        var journal = await _journal.GetForSubjectsAsync([progress.BadgeProgressKey], cancellationToken);
        return new ServiceResult<BadgeProgressDto>(ResultType.Success, BadgeMapping.ToDto(progress, journal));
    }

    private async Task<bool> IsOfferedAsync(Guid kurinKey, string badgeId, CancellationToken cancellationToken)
    {
        var catalog = await _kurinCatalog.ForAsync(kurinKey, cancellationToken);
        return catalog?.OffersBadge(badgeId) == true;
    }

    private async Task PublishSubmittedAsync(
        KurinMemberModel member,
        BadgeProgress progress,
        CancellationToken cancellationToken)
    {
        await _events.PublishAsync(
            new BadgeProgressSubmitted(
                progress.BadgeProgressKey,
                progress.BadgeId,
                member.MemberKey,
                member.Person.FullName,
                member.KurinKey,
                member.GroupKey,
                _currentUserContext.UserId),
            cancellationToken);
    }
}

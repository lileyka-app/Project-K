using MediatR;
using ProjectK.BusinessLogic.Shared.Rules;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.JournalModule;
using ProjectK.Common.Rules.KurinModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.MentorAssignment;

public sealed record AssignMentorCommand(Guid MentorUserKey, Guid GroupKey) : IRequest<ServiceResult<Guid>>;

internal sealed class AssignMentorCommandHandler : IRequestHandler<AssignMentorCommand, ServiceResult<Guid>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMemberModule _members;
    private readonly IBackendCacheService _cache;
    private readonly IAccessChangeStore _accessChanges;
    private readonly IJournalModule _audit;

    public AssignMentorCommandHandler(IUnitOfWork unitOfWork, IMemberModule members, IBackendCacheService cache, IAccessChangeStore accessChanges, IJournalModule audit)
    {
        _unitOfWork = unitOfWork;
        _members = members;
        _cache = cache;
        _accessChanges = accessChanges;
        _audit = audit;
    }

    public async Task<ServiceResult<Guid>> Handle(AssignMentorCommand request, CancellationToken cancellationToken)
    {
        var group = await _unitOfWork.Groups.GetByKeyAsync(request.GroupKey, cancellationToken);
        if (group == null)
        {
            return ServiceResult<Guid>.Failure(ResultType.NotFound, KurinErrors.GroupNotFound, "Group not found.");
        }

        var mentorMember = await _members.FindByAccountAsync(request.MentorUserKey, cancellationToken);
        if (mentorMember == null)
        {
            return ServiceResult<Guid>.Failure(ResultType.NotFound, KurinErrors.MentorNotFound, "Mentor member profile not found.");
        }

        // A person can belong to several kurins, and the summary above names only the newest one.
        // What matters is a membership in this гурток's kurin, wherever else they are.
        var belongsHere = await _unitOfWork.Memberships.GetActiveAsync(mentorMember.MemberKey, group.KurinKey, cancellationToken);
        if (belongsHere is null)
        {
            return ServiceResult<Guid>.Failure(ResultType.Forbidden, KurinErrors.MentorFromAnotherKurin, "Mentor must belong to the same Kurin as the Group.");
        }

        var existingAssignment = await _unitOfWork.MentorAssignments.GetSpecificAssignmentAsync(request.MentorUserKey, request.GroupKey, cancellationToken);
        if (existingAssignment != null && existingAssignment.RevokedAtUtc == null)
        {
            // The existing key used to ride along as Data, but it landed in CreatedAtActionName and the
            // client never read it; the message is what the caller needs.
            return ServiceResult<Guid>.Failure(
                ResultType.Conflict,
                KurinErrors.MentorAlreadyAssigned,
                "Mentor is already assigned to this group.");
        }

        var assignment = new ProjectK.Common.Entities.KurinModule.MentorAssignment
        {
            MentorAssignmentKey = Guid.NewGuid(),
            MentorUserKey = request.MentorUserKey,
            GroupKey = request.GroupKey,
            AssignedAtUtc = DateTime.UtcNow
        };

        _unitOfWork.MentorAssignments.Create(assignment, cancellationToken);
        await _audit.RecordAsync(
            new KurinJournalEntryModel(
                JournalArea.Office,
                JournalActionRules.Office.MentorAssigned,
                assignment.MentorAssignmentKey,
                KurinReportRules.LeadershipRole(OfficeRole.Vykhovnyk),
                mentorMember.MemberKey,
                JournalChangeRules.Added(("group", group.Name)),
                KurinKey: group.KurinKey),
            cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // The assignment itself is what grants гуртковий access — it is read when access is
        // decided. Only the cached scope set has to go, so the next check sees it at once.
        _cache.Invalidate(BackendCacheRules.MentorScopeReads);
        _accessChanges.MarkUser(request.MentorUserKey);

        return new ServiceResult<Guid>(ResultType.Success, assignment.MentorAssignmentKey);
    }
}

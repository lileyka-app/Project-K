using ProjectK.BusinessLogic.Shared.Rules;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Rules.JournalModule;
using ProjectK.Common.Rules.KurinModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.MentorAssignment;

public sealed record AssignMentorCommand(Guid MentorUserKey, Guid GroupKey) : IRequest<ServiceResult<Guid>>;

internal sealed class AssignMentorCommandHandler(
    IUnitOfWork unitOfWork,
    IMemberModule members,
    IBackendCacheService cache,
    IIdentityModule accessChanges,
    IJournalModule audit)
    : IRequestHandler<AssignMentorCommand, ServiceResult<Guid>>
{
    public async Task<ServiceResult<Guid>> Handle(AssignMentorCommand request, CancellationToken cancellationToken)
    {
        var group = await unitOfWork.Groups.GetByKeyAsync(request.GroupKey, cancellationToken);
        if (group == null)
        {
            return ServiceResult<Guid>.Failure(ResultType.NotFound, KurinErrors.GroupNotFound, "Group not found.");
        }

        var mentorMember = await members.FindByAccountAsync(request.MentorUserKey, cancellationToken);
        if (mentorMember == null)
        {
            return ServiceResult<Guid>.Failure(ResultType.NotFound, KurinErrors.MentorNotFound, "Mentor member profile not found.");
        }

        // A person can belong to several kurins, and the summary above names only the newest one.
        // What matters is a membership in this гурток's kurin, wherever else they are.
        var belongsHere = await unitOfWork.Memberships.GetActiveAsync(mentorMember.MemberKey, group.KurinKey, cancellationToken);
        if (belongsHere is null)
        {
            return ServiceResult<Guid>.Failure(ResultType.Forbidden, KurinErrors.MentorFromAnotherKurin, "Mentor must belong to the same Kurin as the Group.");
        }

        var existingAssignment = await unitOfWork.MentorAssignments.GetSpecificAssignmentAsync(request.MentorUserKey, request.GroupKey, cancellationToken);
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

        unitOfWork.MentorAssignments.Create(assignment, cancellationToken);
        await audit.RecordAsync(
            new KurinJournalEntryModel(
                JournalArea.Office,
                JournalActionRules.Office.MentorAssigned,
                assignment.MentorAssignmentKey,
                KurinReportRules.LeadershipRole(OfficeRole.Vykhovnyk),
                mentorMember.MemberKey,
                JournalChangeRules.Added(("group", group.Name)),
                KurinKey: group.KurinKey),
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // The assignment itself is what grants гуртковий access — it is read when access is
        // decided. Only the cached scope set has to go, so the next check sees it at once.
        cache.Invalidate(BackendCacheRules.MentorScopeReads);
        accessChanges.MarkUser(request.MentorUserKey);

        return new ServiceResult<Guid>(ResultType.Success, assignment.MentorAssignmentKey);
    }
}

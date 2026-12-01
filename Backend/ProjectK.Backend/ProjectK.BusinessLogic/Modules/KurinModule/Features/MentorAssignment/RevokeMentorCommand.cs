using ProjectK.BusinessLogic.Shared.Rules;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Rules.JournalModule;
using ProjectK.Common.Rules.KurinModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.MentorAssignment;

public sealed record RevokeMentorCommand(Guid MentorUserKey, Guid GroupKey) : IRequest<ServiceResult<Unit>>;

internal sealed class RevokeMentorCommandHandler(
    IUnitOfWork unitOfWork,
    IBackendCacheService cache,
    IIdentityModule accessChanges,
    IMemberModule members,
    IJournalModule audit)
    : IRequestHandler<RevokeMentorCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(RevokeMentorCommand request, CancellationToken cancellationToken)
    {
        var existingAssignment = await unitOfWork.MentorAssignments.GetSpecificAssignmentAsync(request.MentorUserKey, request.GroupKey, cancellationToken);

        if (existingAssignment == null)
        {
            return ServiceResult<Unit>.Failure(ResultType.NotFound, KurinErrors.MentorAssignmentNotFound, "Mentor assignment not found.");
        }

        if (existingAssignment.RevokedAtUtc != null)
        {
            return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
        }

        existingAssignment.RevokedAtUtc = DateTime.UtcNow;
        unitOfWork.MentorAssignments.Update(existingAssignment, cancellationToken);

        var group = await unitOfWork.Groups.GetByKeyAsync(request.GroupKey, cancellationToken);
        var mentor = await members.FindByAccountAsync(request.MentorUserKey, cancellationToken);
        await audit.RecordAsync(
            new KurinJournalEntryModel(
                JournalArea.Office,
                JournalActionRules.Office.MentorRevoked,
                existingAssignment.MentorAssignmentKey,
                KurinReportRules.LeadershipRole(OfficeRole.Vykhovnyk),
                mentor?.MemberKey,
                JournalChangeRules.Removed(("group", group?.Name)),
                KurinKey: group?.KurinKey),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Revocation must take effect at once, not after the TTL — otherwise the
        // mentor keeps write access to the group until the cached set expires.
        cache.Invalidate(BackendCacheRules.MentorScopeReads);
        accessChanges.MarkUser(request.MentorUserKey);

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

using ProjectK.Common.Enums.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Onboarding;

public sealed record RejectWaitlistEntryCommand(Guid WaitlistEntryKey, string? Note) : IRequest<ServiceResult<Guid>>;

internal sealed class RejectWaitlistEntryCommandHandler(
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUserContext)
    : IRequestHandler<RejectWaitlistEntryCommand, ServiceResult<Guid>>
{
    public async Task<ServiceResult<Guid>> Handle(RejectWaitlistEntryCommand request, CancellationToken cancellationToken)
    {
        var entry = await unitOfWork.WaitlistEntries.GetByKeyAsync(request.WaitlistEntryKey, cancellationToken);
        if (entry == null)
        {
            return ServiceResult<Guid>.Failure(ResultType.NotFound, IdentityErrors.WaitlistEntryNotFound, "Waitlist entry not found.");
        }

        entry.VerificationStatus = WaitlistVerificationStatus.Rejected;
        entry.ReviewedAtUtc = DateTime.UtcNow;
        entry.ReviewedByUserKey = currentUserContext.UserId;
        entry.VerificationNote = request.Note;

        unitOfWork.WaitlistEntries.Update(entry, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ServiceResult<Guid>(ResultType.Success, entry.WaitlistEntryKey);
    }
}

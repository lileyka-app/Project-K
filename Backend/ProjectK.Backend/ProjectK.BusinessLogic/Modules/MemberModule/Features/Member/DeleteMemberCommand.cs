using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Events.MemberModule;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Rules.JournalModule;

namespace ProjectK.BusinessLogic.Modules.MemberModule.Features.Member;

public sealed class DeleteMemberCommand : IRequest<ServiceResult<Unit>>
{
    public Guid MemberKey { get; set; }
    public DeleteMemberCommand(Guid memberKey)
    {
        MemberKey = memberKey;
    }
}

internal sealed class DeleteMemberCommandHandler(
    IUnitOfWork unitOfWork,
    IMemberModule members,
    IJournalModule audit,
    IDomainEventPublisher events)
    : IRequestHandler<DeleteMemberCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(DeleteMemberCommand request, CancellationToken cancellationToken)
    {
        if (request.MemberKey == Guid.Empty)
        {
            return ServiceResult<Unit>.Failure(
                ResultType.BadRequest,
                MemberErrors.MemberKeyRequired,
                "MemberKey cannot be empty.");
        }
        var exists = await members.ExistsAsync(request.MemberKey, cancellationToken);
        if (!exists)
        {
            return ServiceResult<Unit>.Failure(
                ResultType.NotFound,
                MemberErrors.MemberNotFound,
                $"Member with key {request.MemberKey} not found.");
        }
        // Recorded while the person can still be named and placed; their card goes with them.
        var person = await members.FindAsync(request.MemberKey, cancellationToken);
        await audit.RecordAsync(
            new KurinJournalEntryModel(
                JournalArea.Member,
                JournalActionRules.Member.Deleted,
                request.MemberKey,
                person?.FullName ?? string.Empty,
                request.MemberKey,
                JournalChangeRules.Removed(("firstName", person?.FirstName), ("lastName", person?.LastName))),
            cancellationToken);

        if (await unitOfWork.Members.GetByKeyAsync(request.MemberKey, cancellationToken) is { } member)
        {
            unitOfWork.Members.Delete(member, cancellationToken);
            await events.PublishAsync(new MembersRemoved([request.MemberKey]), cancellationToken);
        }

        var changes = await unitOfWork.SaveChangesAsync(cancellationToken);
        if (changes <= 0)
        {
            return ServiceResult<Unit>.Failure(
                ResultType.InternalServerError,
                MemberErrors.MemberDeleteFailed,
                "Failed to delete Member due to internal error.");
        }
        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

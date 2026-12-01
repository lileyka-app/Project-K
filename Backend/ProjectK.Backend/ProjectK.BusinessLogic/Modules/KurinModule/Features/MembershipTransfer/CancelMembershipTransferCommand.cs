using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Exceptions;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.MembershipTransfer;

/// <summary>The asking kurin withdraws a request nobody has answered yet.</summary>
public sealed record CancelMembershipTransferCommand(Guid KurinKey, Guid MembershipRequestKey) : IRequest<ServiceResult<Unit>>;

internal sealed class CancelMembershipTransferCommandHandler(
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser,
    TimeProvider time)
    : IRequestHandler<CancelMembershipTransferCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(CancelMembershipTransferCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.KurinKey != request.KurinKey)
        {
            return ServiceResult<Unit>.Failure(ResultType.Forbidden, KurinErrors.MembershipRequestOtherKurin, "A kurin reads and answers only its own requests.");
        }

        var asked = await unitOfWork.MembershipTransfers.GetAsync(request.MembershipRequestKey, cancellationToken);
        if (asked is null || asked.ToKurinKey != request.KurinKey)
        {
            return ServiceResult<Unit>.Failure(ResultType.NotFound, KurinErrors.RequestNotFound, "No such request from this kurin.");
        }

        var now = time.GetUtcNow().UtcDateTime;
        if (!asked.IsOpen(now))
        {
            return ServiceResult<Unit>.Failure(ResultType.Conflict, KurinErrors.RequestClosed, "The request was already answered, withdrawn or has lapsed.");
        }

        asked.Close(MembershipTransferStatus.Cancelled, now, currentUser.UserId);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (StaleRowException)
        {
            return ServiceResult<Unit>.Failure(ResultType.Conflict, KurinErrors.RequestClosed, "The request was already answered, withdrawn or has lapsed.");
        }

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

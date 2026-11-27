using MediatR;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.MembershipTransfer;

/// <summary>
/// How many requests from other kurins still wait for this kurin's answer: the menu's dot. A count and
/// nothing else, since the menu asks on every page.
/// </summary>
public sealed record CountWaitingMembershipTransfersQuery(Guid KurinKey) : IRequest<ServiceResult<int>>;

internal sealed class CountWaitingMembershipTransfersQueryHandler
    : IRequestHandler<CountWaitingMembershipTransfersQuery, ServiceResult<int>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserContext _currentUser;
    private readonly TimeProvider _time;

    public CountWaitingMembershipTransfersQueryHandler(IUnitOfWork unitOfWork, ICurrentUserContext currentUser, TimeProvider time)
    {
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _time = time;
    }

    public async Task<ServiceResult<int>> Handle(CountWaitingMembershipTransfersQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser.KurinKey != request.KurinKey)
        {
            return ServiceResult<int>.Failure(ResultType.Forbidden, KurinErrors.MembershipRequestOtherKurin, "A kurin reads and answers only its own requests.");
        }

        var waiting = await _unitOfWork.MembershipTransfers.CountOpenToAnswerAsync(
            request.KurinKey, _time.GetUtcNow().UtcDateTime, cancellationToken);
        return new ServiceResult<int>(ResultType.Success, waiting);
    }
}

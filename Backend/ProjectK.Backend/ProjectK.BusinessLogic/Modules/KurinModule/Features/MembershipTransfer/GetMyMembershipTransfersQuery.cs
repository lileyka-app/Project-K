using MediatR;
using ProjectK.BusinessLogic.Modules.KurinModule.Features.MembershipTransfer;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.MembershipTransfer;

/// <summary>
/// The kurins waiting on the signed-in person's own answer: requests across the youth and senior
/// lines that no kurin answers for them (<see cref="MembershipTransferOptionsService"/>).
/// </summary>
public sealed record GetMyMembershipTransfersQuery : IRequest<ServiceResult<IReadOnlyList<MyMembershipTransferDto>>>;

internal sealed class GetMyMembershipTransfersQueryHandler
    : IRequestHandler<GetMyMembershipTransfersQuery, ServiceResult<IReadOnlyList<MyMembershipTransferDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentMember _currentMember;
    private readonly TimeProvider _time;

    public GetMyMembershipTransfersQueryHandler(IUnitOfWork unitOfWork, ICurrentMember currentMember, TimeProvider time)
    {
        _unitOfWork = unitOfWork;
        _currentMember = currentMember;
        _time = time;
    }

    public async Task<ServiceResult<IReadOnlyList<MyMembershipTransferDto>>> Handle(GetMyMembershipTransfersQuery request, CancellationToken cancellationToken)
    {
        var me = await _currentMember.FindAsync(cancellationToken);
        if (me is null)
        {
            return new ServiceResult<IReadOnlyList<MyMembershipTransferDto>>(ResultType.Success, []);
        }

        var open = await _unitOfWork.MembershipTransfers.GetOpenForMemberAsync(me.MemberKey, _time.GetUtcNow().UtcDateTime, cancellationToken);
        var result = new List<MyMembershipTransferDto>(open.Count);
        foreach (var invitation in open)
        {
            var kurin = await _unitOfWork.Kurins.GetByKeyAsync(invitation.ToKurinKey, cancellationToken);
            result.Add(new MyMembershipTransferDto(
                invitation.MembershipTransferKey,
                kurin.ToRequestKurinDto(invitation.ToKurinKey),
                invitation.MembershipKind,
                invitation.CreatedAtUtc,
                invitation.ExpiresAtUtc));
        }

        return new ServiceResult<IReadOnlyList<MyMembershipTransferDto>>(ResultType.Success, result);
    }
}

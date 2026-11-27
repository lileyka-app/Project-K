using MediatR;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;
using RequestEntity = ProjectK.Common.Entities.KurinModule.MembershipTransfer;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.MembershipTransfer;

/// <summary>
/// A kurin's requests both ways: those its Звʼязковий has to answer, and those it sent. The person is
/// named on both sides — the answering kurin knows them, and the asking one was handed their code.
/// </summary>
public sealed record GetMembershipTransfersQuery(Guid KurinKey) : IRequest<ServiceResult<MembershipTransfersDto>>;

internal sealed class GetMembershipTransfersQueryHandler
    : IRequestHandler<GetMembershipTransfersQuery, ServiceResult<MembershipTransfersDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMemberModule _members;
    private readonly MembershipMoveService _moves;
    private readonly ICurrentUserContext _currentUser;
    private readonly TimeProvider _time;

    public GetMembershipTransfersQueryHandler(
        IUnitOfWork unitOfWork,
        IMemberModule members,
        MembershipMoveService moves,
        ICurrentUserContext currentUser,
        TimeProvider time)
    {
        _unitOfWork = unitOfWork;
        _members = members;
        _moves = moves;
        _currentUser = currentUser;
        _time = time;
    }

    public async Task<ServiceResult<MembershipTransfersDto>> Handle(GetMembershipTransfersQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser.KurinKey != request.KurinKey)
        {
            return ServiceResult<MembershipTransfersDto>.Failure(ResultType.Forbidden, KurinErrors.MembershipRequestOtherKurin, "A kurin reads and answers only its own requests.");
        }

        var requests = await _unitOfWork.MembershipTransfers.GetForKurinAsync(request.KurinKey, cancellationToken);
        var names = (await _members.GetByKeysAsync(requests.Select(r => r.MemberKey).Distinct().ToList(), cancellationToken))
            .ToDictionary(m => m.MemberKey, m => m.FullName);

        var kurins = new Dictionary<Guid, MembershipTransferKurinDto>();
        foreach (var kurinKey in requests.SelectMany(r => r.FromKurinKey is { } from ? new[] { from, r.ToKurinKey } : new[] { r.ToKurinKey }).Distinct())
        {
            var kurin = await _unitOfWork.Kurins.GetByKeyAsync(kurinKey, cancellationToken);
            kurins[kurinKey] = kurin.ToRequestKurinDto(kurinKey);
        }

        var now = _time.GetUtcNow().UtcDateTime;
        var incoming = new List<MembershipTransferDto>();
        var outgoing = new List<MembershipTransferDto>();
        foreach (var r in requests)
        {
            var answering = r.FromKurinKey == request.KurinKey;
            var owed = answering && r.Kind == MembershipTransferKind.Move && r.IsOpen(now)
                ? await _moves.OwedToLeaveAsync(r.MemberKey, request.KurinKey, cancellationToken)
                : 0;
            var dto = new MembershipTransferDto(
                r.MembershipTransferKey,
                r.Kind,
                StatusOf(r, now),
                r.MemberKey,
                names.GetValueOrDefault(r.MemberKey, string.Empty),
                r.FromKurinKey is { } fromKey ? kurins[fromKey] : null,
                kurins[r.ToKurinKey],
                r.MembershipKind,
                r.CreatedAtUtc,
                r.ExpiresAtUtc,
                r.DecidedAtUtc,
                owed);
            (answering ? incoming : outgoing).Add(dto);
        }

        return new ServiceResult<MembershipTransfersDto>(ResultType.Success, new MembershipTransfersDto(incoming, outgoing));
    }

    private static string StatusOf(RequestEntity request, DateTime now) =>
        request.Status == MembershipTransferStatus.Pending && now >= request.ExpiresAtUtc
            ? "Expired"
            : request.Status.ToString();
}

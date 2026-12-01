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

/// <summary>
/// The kurin's former members as its Звʼязковий sees them before taking someone back: each with the
/// kurins they stand in now. Taking back someone who stands nowhere is immediate; anyone else is asked
/// for, «перевести» or «ще й до нас», so the Звʼязковий has to know which kurin answers.
/// </summary>
public sealed record GetFormerStandingQuery(Guid KurinKey) : IRequest<ServiceResult<IReadOnlyList<FormerMemberStandingDto>>>;

internal sealed class GetFormerStandingQueryHandler
    : IRequestHandler<GetFormerStandingQuery, ServiceResult<IReadOnlyList<FormerMemberStandingDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserContext _currentUser;
    private readonly MembershipMoveService _moves;

    public GetFormerStandingQueryHandler(IUnitOfWork unitOfWork, ICurrentUserContext currentUser, MembershipMoveService moves)
    {
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _moves = moves;
    }

    public async Task<ServiceResult<IReadOnlyList<FormerMemberStandingDto>>> Handle(GetFormerStandingQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser.KurinKey != request.KurinKey)
        {
            return ServiceResult<IReadOnlyList<FormerMemberStandingDto>>.Failure(ResultType.Forbidden, KurinErrors.MembershipRequestOtherKurin, "A kurin reads and answers only its own requests.");
        }

        var former = await _unitOfWork.Memberships.GetFormerInKurinAsync(request.KurinKey, cancellationToken);
        var kurins = new Dictionary<Guid, MembershipTransferKurinDto>();
        var result = new List<FormerMemberStandingDto>(former.Count);
        foreach (var person in former)
        {
            var standsIn = new List<MembershipTransferKurinDto>();
            foreach (var membership in await _unitOfWork.Memberships.GetActiveForMemberAsync(person.MemberKey, cancellationToken))
            {
                if (!kurins.TryGetValue(membership.KurinKey, out var kurin))
                {
                    var found = await _unitOfWork.Kurins.GetByKeyAsync(membership.KurinKey, cancellationToken);
                    kurin = found.ToRequestKurinDto(membership.KurinKey);
                    kurins[membership.KurinKey] = kurin;
                }

                standsIn.Add(kurin);
            }

            result.Add(new FormerMemberStandingDto(person, standsIn, await _moves.TransferOptionsAsync(person.MemberKey, request.KurinKey, cancellationToken)));
        }

        return new ServiceResult<IReadOnlyList<FormerMemberStandingDto>>(ResultType.Success, result);
    }
}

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

/// <summary>
/// The kurins waiting on the signed-in person's own answer: requests across the youth and senior
/// lines that no kurin answers for them (<see cref="MembershipMoveService"/>).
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

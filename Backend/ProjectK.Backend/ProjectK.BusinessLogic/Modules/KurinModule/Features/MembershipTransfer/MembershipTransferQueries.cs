using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.KurinModule;
using RequestEntity = ProjectK.Common.Entities.KurinModule.MembershipTransfer;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.MembershipTransfer;

/// <summary>
/// How many requests from other kurins still wait for this kurin's answer: the menu's dot. A count and
/// nothing else, since the menu asks on every page.
/// </summary>
public sealed record CountWaitingMembershipTransfersQuery(Guid KurinKey) : IRequest<ServiceResult<int>>;

internal sealed class CountWaitingMembershipTransfersQueryHandler(
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser,
    TimeProvider time)
    : IRequestHandler<CountWaitingMembershipTransfersQuery, ServiceResult<int>>
{
    public async Task<ServiceResult<int>> Handle(CountWaitingMembershipTransfersQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.KurinKey != request.KurinKey)
        {
            return ServiceResult<int>.Failure(ResultType.Forbidden, KurinErrors.MembershipRequestOtherKurin, "A kurin reads and answers only its own requests.");
        }

        var waiting = await unitOfWork.MembershipTransfers.CountOpenToAnswerAsync(
            request.KurinKey, time.GetUtcNow().UtcDateTime, cancellationToken);
        return new ServiceResult<int>(ResultType.Success, waiting);
    }
}

/// <summary>
/// The kurin's former members as its Звʼязковий sees them before taking someone back: each with the
/// kurins they stand in now. Taking back someone who stands nowhere is immediate; anyone else is asked
/// for, «перевести» or «ще й до нас», so the Звʼязковий has to know which kurin answers.
/// </summary>
public sealed record GetFormerStandingQuery(Guid KurinKey) : IRequest<ServiceResult<IReadOnlyList<FormerMemberStandingDto>>>;

internal sealed class GetFormerStandingQueryHandler(
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser,
    MembershipMoveService moves)
    : IRequestHandler<GetFormerStandingQuery, ServiceResult<IReadOnlyList<FormerMemberStandingDto>>>
{
    public async Task<ServiceResult<IReadOnlyList<FormerMemberStandingDto>>> Handle(GetFormerStandingQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.KurinKey != request.KurinKey)
        {
            return ServiceResult<IReadOnlyList<FormerMemberStandingDto>>.Failure(ResultType.Forbidden, KurinErrors.MembershipRequestOtherKurin, "A kurin reads and answers only its own requests.");
        }

        var former = await unitOfWork.Memberships.GetFormerInKurinAsync(request.KurinKey, cancellationToken);
        var kurins = new Dictionary<Guid, MembershipTransferKurinDto>();
        var result = new List<FormerMemberStandingDto>(former.Count);
        foreach (var person in former)
        {
            var standsIn = new List<MembershipTransferKurinDto>();
            foreach (var membership in await unitOfWork.Memberships.GetActiveForMemberAsync(person.MemberKey, cancellationToken))
            {
                if (!kurins.TryGetValue(membership.KurinKey, out var kurin))
                {
                    var found = await unitOfWork.Kurins.GetByKeyAsync(membership.KurinKey, cancellationToken);
                    kurin = found.ToRequestKurinDto(membership.KurinKey);
                    kurins[membership.KurinKey] = kurin;
                }

                standsIn.Add(kurin);
            }

            result.Add(new FormerMemberStandingDto(person, standsIn, await moves.TransferOptionsAsync(person.MemberKey, request.KurinKey, cancellationToken)));
        }

        return new ServiceResult<IReadOnlyList<FormerMemberStandingDto>>(ResultType.Success, result);
    }
}

/// <summary>
/// A kurin's requests both ways: those its Звʼязковий has to answer, and those it sent. The person is
/// named on both sides — the answering kurin knows them, and the asking one was handed their code.
/// </summary>
public sealed record GetMembershipTransfersQuery(Guid KurinKey) : IRequest<ServiceResult<MembershipTransfersDto>>;

internal sealed class GetMembershipTransfersQueryHandler(
    IUnitOfWork unitOfWork,
    IMemberModule members,
    MembershipMoveService moves,
    ICurrentUserContext currentUser,
    TimeProvider time)
    : IRequestHandler<GetMembershipTransfersQuery, ServiceResult<MembershipTransfersDto>>
{
    public async Task<ServiceResult<MembershipTransfersDto>> Handle(GetMembershipTransfersQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.KurinKey != request.KurinKey)
        {
            return ServiceResult<MembershipTransfersDto>.Failure(ResultType.Forbidden, KurinErrors.MembershipRequestOtherKurin, "A kurin reads and answers only its own requests.");
        }

        var requests = await unitOfWork.MembershipTransfers.GetForKurinAsync(request.KurinKey, cancellationToken);
        var names = (await members.GetByKeysAsync(requests.Select(r => r.MemberKey).Distinct().ToList(), cancellationToken))
            .ToDictionary(m => m.MemberKey, m => m.FullName);

        var kurins = new Dictionary<Guid, MembershipTransferKurinDto>();
        foreach (var kurinKey in requests.SelectMany(r => r.FromKurinKey is { } from ? new[] { from, r.ToKurinKey } : new[] { r.ToKurinKey }).Distinct())
        {
            var kurin = await unitOfWork.Kurins.GetByKeyAsync(kurinKey, cancellationToken);
            kurins[kurinKey] = kurin.ToRequestKurinDto(kurinKey);
        }

        var now = time.GetUtcNow().UtcDateTime;
        var incoming = new List<MembershipTransferDto>();
        var outgoing = new List<MembershipTransferDto>();
        foreach (var r in requests)
        {
            var answering = r.FromKurinKey == request.KurinKey;
            var owed = answering && r.Kind == MembershipTransferKind.Move && r.IsOpen(now)
                ? await moves.OwedToLeaveAsync(r.MemberKey, request.KurinKey, cancellationToken)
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

internal sealed class GetMyMembershipTransfersQueryHandler(
    IUnitOfWork unitOfWork,
    ICurrentMember currentMember,
    TimeProvider time)
    : IRequestHandler<GetMyMembershipTransfersQuery, ServiceResult<IReadOnlyList<MyMembershipTransferDto>>>
{
    public async Task<ServiceResult<IReadOnlyList<MyMembershipTransferDto>>> Handle(GetMyMembershipTransfersQuery request, CancellationToken cancellationToken)
    {
        var me = await currentMember.FindAsync(cancellationToken);
        if (me is null)
        {
            return new ServiceResult<IReadOnlyList<MyMembershipTransferDto>>(ResultType.Success, []);
        }

        var open = await unitOfWork.MembershipTransfers.GetOpenForMemberAsync(me.MemberKey, time.GetUtcNow().UtcDateTime, cancellationToken);
        var result = new List<MyMembershipTransferDto>(open.Count);
        foreach (var invitation in open)
        {
            var kurin = await unitOfWork.Kurins.GetByKeyAsync(invitation.ToKurinKey, cancellationToken);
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

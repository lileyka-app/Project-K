using MediatR;
using ProjectK.BusinessLogic.Modules.KurinModule.Features.MembershipTransfer;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Membership;

/// <summary>
/// Resolves a public code to the card a провід confirms before asking for someone. Exact match
/// only — a code is something a person hands over, not something to be guessed at.
/// </summary>
public sealed record FindMemberByPublicIdQuery(Guid KurinKey, string PublicId)
    : IRequest<ServiceResult<MembershipCandidateDto>>;

internal sealed class FindMemberByPublicIdQueryHandler
    : IRequestHandler<FindMemberByPublicIdQuery, ServiceResult<MembershipCandidateDto>>
{
    private readonly IMemberModule _members;
    private readonly IUnitOfWork _kurinData;
    private readonly MembershipMoveService _moves;

    public FindMemberByPublicIdQueryHandler(IMemberModule members, IUnitOfWork kurinData, MembershipMoveService moves)
    {
        _members = members;
        _kurinData = kurinData;
        _moves = moves;
    }

    public async Task<ServiceResult<MembershipCandidateDto>> Handle(
        FindMemberByPublicIdQuery request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.PublicId))
        {
            return ServiceResult<MembershipCandidateDto>.Failure(
                ResultType.BadRequest, KurinErrors.PublicIdRequired, "A public code is required.");
        }

        var card = await _members.FindByPublicIdAsync(request.PublicId, cancellationToken);
        if (card is null)
        {
            // The same answer whether the code is malformed or simply nobody's — a lookup that
            // distinguished them would let someone map out which codes exist.
            return ServiceResult<MembershipCandidateDto>.Failure(
                ResultType.NotFound, KurinErrors.NoSuchCode, "No one has that code.");
        }

        var standing = await _kurinData.Memberships.GetActiveForMemberAsync(card.MemberKey, cancellationToken);
        var elsewhere = new List<MembershipTransferKurinDto>();
        foreach (var membership in standing.Where(m => m.KurinKey != request.KurinKey))
        {
            var kurin = await _kurinData.Kurins.GetByKeyAsync(membership.KurinKey, cancellationToken);
            elsewhere.Add(kurin.ToRequestKurinDto(membership.KurinKey));
        }

        return new ServiceResult<MembershipCandidateDto>(
            ResultType.Success,
            new MembershipCandidateDto(
                card.ToCandidateDto(standing.Count),
                standing.Any(m => m.KurinKey == request.KurinKey),
                elsewhere,
                await _moves.TransferOptionsAsync(card.MemberKey, request.KurinKey, cancellationToken)));
    }
}

/// <summary>
/// Who used to belong to this kurin.
/// <para>
/// Without this the провід could remove someone and then not reach them at all: every membership
/// read filters the closed rows out, so a person who left vanished from every screen, and taking
/// them back needed the public code they themselves hold. The данні were never lost — the row
/// survives with its <c>LeftAtUtc</c>, and so do the проби and вмілості — but nobody in the
/// kurin could see them.
/// </para>
/// </summary>
public sealed record GetFormerMembersQuery(Guid KurinKey)
    : IRequest<ServiceResult<IReadOnlyCollection<FormerMemberDto>>>;

internal sealed class GetFormerMembersQueryHandler
    : IRequestHandler<GetFormerMembersQuery, ServiceResult<IReadOnlyCollection<FormerMemberDto>>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetFormerMembersQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<ServiceResult<IReadOnlyCollection<FormerMemberDto>>> Handle(
        GetFormerMembersQuery request,
        CancellationToken cancellationToken)
    {
        if (request.KurinKey == Guid.Empty)
        {
            return ServiceResult<IReadOnlyCollection<FormerMemberDto>>.Failure(
                ResultType.BadRequest, KurinErrors.KurinKeyRequired, "A kurin is required.");
        }

        var kurin = await _unitOfWork.Kurins.GetByKeyAsync(request.KurinKey, cancellationToken);
        if (kurin is null)
        {
            return ServiceResult<IReadOnlyCollection<FormerMemberDto>>.Failure(
                ResultType.NotFound, KurinErrors.KurinNotFound, "No such kurin.");
        }

        var former = await _unitOfWork.Memberships.GetFormerInKurinAsync(request.KurinKey, cancellationToken);

        return new ServiceResult<IReadOnlyCollection<FormerMemberDto>>(ResultType.Success, former);
    }
}

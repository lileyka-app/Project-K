using ProjectK.BusinessLogic.Modules.MemberModule.Services;
using ProjectK.Common.Dtos.MemberModule;

namespace ProjectK.BusinessLogic.Modules.MemberModule.Features.Card;

/// <summary>A QR for checking the card that works for <see cref="MemberCardService.CheckLifetime"/>.</summary>
public sealed record GetMyCardCheckCodeQuery : IRequest<ServiceResult<CardCodeDto>>;

internal sealed class GetMyCardCheckCodeQueryHandler(
    ICurrentMember me,
    MemberCardService cards,
    ICardTokenService signer,
    IQrCodeService qrCodes,
    TimeProvider time)
    : IRequestHandler<GetMyCardCheckCodeQuery, ServiceResult<CardCodeDto>>
{
    private readonly ICurrentMember _me = me;

    public async Task<ServiceResult<CardCodeDto>> Handle(GetMyCardCheckCodeQuery request, CancellationToken cancellationToken)
    {
        var me = await _me.ReadMemberAsync(cancellationToken);
        if (me is null)
        {
            return MemberErrors.NoMember<CardCodeDto>();
        }

        if (!(await cards.AllowanceAsync(me.Person.MemberKey, cancellationToken)).MayShare)
        {
            return ServiceResult<CardCodeDto>.Failure(
                ResultType.Forbidden, MemberErrors.CardSharingNotAllowed, "This card may not be shared.");
        }

        var expires = time.GetUtcNow().UtcDateTime + MemberCardService.CheckLifetime;
        var url = cards.SiteUrl(MemberCardService.CheckPath + signer.Sign(me.Person.MemberKey, expires));
        return new ServiceResult<CardCodeDto>(ResultType.Success, new CardCodeDto(url, qrCodes.ToPngDataUrl(url), expires));
    }
}

/// <summary>The person's own card: what they may share, what they chose, the permanent link.</summary>
public sealed record GetMyCardQuery : IRequest<ServiceResult<MyCardDto>>;

internal sealed class GetMyCardQueryHandler(
    ICurrentMember me,
    MemberCardService cards)
    : IRequestHandler<GetMyCardQuery, ServiceResult<MyCardDto>>
{
    private readonly ICurrentMember _me = me;

    public async Task<ServiceResult<MyCardDto>> Handle(GetMyCardQuery request, CancellationToken cancellationToken)
    {
        var me = await _me.ReadMemberAsync(cancellationToken);
        return me is null
            ? MemberErrors.NoMember<MyCardDto>()
            : new ServiceResult<MyCardDto>(ResultType.Success, await cards.MineAsync(me.Person.MemberKey, cancellationToken));
    }
}

/// <summary>
/// The transfer code as a QR: a link that opens «Склад куреня» with the code already typed in, for
/// the Звʼязковий of the kurin the person is going to.
/// </summary>
public sealed record GetMyTransferCodeQuery : IRequest<ServiceResult<CardCodeDto>>;

internal sealed class GetMyTransferCodeQueryHandler(
    ICurrentMember me,
    MemberCardService cards,
    IMemberModule members,
    IQrCodeService qrCodes)
    : IRequestHandler<GetMyTransferCodeQuery, ServiceResult<CardCodeDto>>
{
    public const string TransferPath = "/kurin/transfers?code=";

    private readonly ICurrentMember _me = me;

    public async Task<ServiceResult<CardCodeDto>> Handle(GetMyTransferCodeQuery request, CancellationToken cancellationToken)
    {
        var me = await _me.ReadMemberAsync(cancellationToken);
        if (me is null)
        {
            return MemberErrors.NoMember<CardCodeDto>();
        }

        if (await members.GetPublicIdAsync(me.Person.MemberKey, cancellationToken) is not { } publicId)
        {
            return ServiceResult<CardCodeDto>.Failure(ResultType.NotFound, MemberErrors.PublicIdNotFound, "The member record has no public id.");
        }

        var url = cards.SiteUrl(TransferPath + publicId);
        return new ServiceResult<CardCodeDto>(ResultType.Success, new CardCodeDto(url, qrCodes.ToPngDataUrl(url), null));
    }
}

/// <summary>
/// The card behind a «перевірити» QR, read live and stamped with the moment it was checked. Any
/// failure — a forged or expired token, a person who may no longer share — is the same not-found.
/// </summary>
public sealed record ReadCheckedCardQuery(string Token) : IRequest<ServiceResult<PublicCardDto>>;

internal sealed class ReadCheckedCardQueryHandler(
    MemberCardService cards,
    ICardTokenService signer,
    TimeProvider time)
    : IRequestHandler<ReadCheckedCardQuery, ServiceResult<PublicCardDto>>
{
    public async Task<ServiceResult<PublicCardDto>> Handle(ReadCheckedCardQuery request, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow().UtcDateTime;
        if (signer.Read(request.Token, now) is not { } memberKey)
        {
            return MemberErrors.NoCard<PublicCardDto>();
        }

        var allowance = await cards.AllowanceAsync(memberKey, cancellationToken);
        return allowance.MayShare
            ? await cards.SharedAsync(memberKey, allowance, now, cancellationToken)
            : MemberErrors.NoCard<PublicCardDto>();
    }
}

/// <summary>
/// The card behind a permanent link; not-found once the link is off or no longer allowed, and a link
/// no longer allowed is dropped then and there.
/// </summary>
public sealed record ReadLinkedCardQuery(string Token) : IRequest<ServiceResult<PublicCardDto>>;

internal sealed class ReadLinkedCardQueryHandler(
    MemberCardService cards,
    IUnitOfWork unitOfWork)
    : IRequestHandler<ReadLinkedCardQuery, ServiceResult<PublicCardDto>>
{
    public async Task<ServiceResult<PublicCardDto>> Handle(ReadLinkedCardQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Token) || request.Token.Length > 64
            || await unitOfWork.MemberCardShares.GetByLinkTokenAsync(request.Token, cancellationToken) is not { } share)
        {
            return MemberErrors.NoCard<PublicCardDto>();
        }

        var allowance = await cards.AllowanceAsync(share.MemberKey, cancellationToken);
        if (!allowance.MayLink)
        {
            await cards.ForgetLinkAsync(share, cancellationToken);
            return MemberErrors.NoCard<PublicCardDto>();
        }

        return await cards.SharedAsync(share.MemberKey, allowance, null, cancellationToken);
    }
}

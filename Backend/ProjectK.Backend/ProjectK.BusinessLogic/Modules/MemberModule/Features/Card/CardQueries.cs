using MediatR;
using ProjectK.BusinessLogic.Modules.MemberModule.Services;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.MemberModule.Features.Card;

/// <summary>A QR for checking the card that works for <see cref="MemberCardService.CheckLifetime"/>.</summary>
public sealed record GetMyCardCheckCodeQuery : IRequest<ServiceResult<CardCodeDto>>;

internal sealed class GetMyCardCheckCodeQueryHandler : IRequestHandler<GetMyCardCheckCodeQuery, ServiceResult<CardCodeDto>>
{
    private readonly ICurrentMember _me;
    private readonly MemberCardService _cards;
    private readonly ICardTokenService _signer;
    private readonly IQrCodeService _qrCodes;
    private readonly TimeProvider _time;

    public GetMyCardCheckCodeQueryHandler(ICurrentMember me, MemberCardService cards, ICardTokenService signer, IQrCodeService qrCodes, TimeProvider time)
    {
        _me = me;
        _cards = cards;
        _signer = signer;
        _qrCodes = qrCodes;
        _time = time;
    }

    public async Task<ServiceResult<CardCodeDto>> Handle(GetMyCardCheckCodeQuery request, CancellationToken cancellationToken)
    {
        var me = await _me.ReadMemberAsync(cancellationToken);
        if (me is null)
        {
            return MemberErrors.NoMember<CardCodeDto>();
        }

        if (!(await _cards.AllowanceAsync(me.Person.MemberKey, cancellationToken)).MayShare)
        {
            return ServiceResult<CardCodeDto>.Failure(
                ResultType.Forbidden, MemberErrors.CardSharingNotAllowed, "This card may not be shared.");
        }

        var expires = _time.GetUtcNow().UtcDateTime + MemberCardService.CheckLifetime;
        var url = _cards.SiteUrl(MemberCardService.CheckPath + _signer.Sign(me.Person.MemberKey, expires));
        return new ServiceResult<CardCodeDto>(ResultType.Success, new CardCodeDto(url, _qrCodes.ToPngDataUrl(url), expires));
    }
}

/// <summary>The person's own card: what they may share, what they chose, the permanent link.</summary>
public sealed record GetMyCardQuery : IRequest<ServiceResult<MyCardDto>>;

internal sealed class GetMyCardQueryHandler : IRequestHandler<GetMyCardQuery, ServiceResult<MyCardDto>>
{
    private readonly ICurrentMember _me;
    private readonly MemberCardService _cards;

    public GetMyCardQueryHandler(ICurrentMember me, MemberCardService cards)
    {
        _me = me;
        _cards = cards;
    }

    public async Task<ServiceResult<MyCardDto>> Handle(GetMyCardQuery request, CancellationToken cancellationToken)
    {
        var me = await _me.ReadMemberAsync(cancellationToken);
        return me is null
            ? MemberErrors.NoMember<MyCardDto>()
            : new ServiceResult<MyCardDto>(ResultType.Success, await _cards.MineAsync(me.Person.MemberKey, cancellationToken));
    }
}

/// <summary>
/// The transfer code as a QR: a link that opens «Склад куреня» with the code already typed in, for
/// the Звʼязковий of the kurin the person is going to.
/// </summary>
public sealed record GetMyTransferCodeQuery : IRequest<ServiceResult<CardCodeDto>>;

internal sealed class GetMyTransferCodeQueryHandler : IRequestHandler<GetMyTransferCodeQuery, ServiceResult<CardCodeDto>>
{
    public const string TransferPath = "/kurin/transfers?code=";

    private readonly ICurrentMember _me;
    private readonly MemberCardService _cards;
    private readonly IMemberModule _members;
    private readonly IQrCodeService _qrCodes;

    public GetMyTransferCodeQueryHandler(ICurrentMember me, MemberCardService cards, IMemberModule members, IQrCodeService qrCodes)
    {
        _me = me;
        _cards = cards;
        _members = members;
        _qrCodes = qrCodes;
    }

    public async Task<ServiceResult<CardCodeDto>> Handle(GetMyTransferCodeQuery request, CancellationToken cancellationToken)
    {
        var me = await _me.ReadMemberAsync(cancellationToken);
        if (me is null)
        {
            return MemberErrors.NoMember<CardCodeDto>();
        }

        if (await _members.GetPublicIdAsync(me.Person.MemberKey, cancellationToken) is not { } publicId)
        {
            return ServiceResult<CardCodeDto>.Failure(ResultType.NotFound, MemberErrors.PublicIdNotFound, "The member record has no public id.");
        }

        var url = _cards.SiteUrl(TransferPath + publicId);
        return new ServiceResult<CardCodeDto>(ResultType.Success, new CardCodeDto(url, _qrCodes.ToPngDataUrl(url), null));
    }
}

/// <summary>
/// The card behind a «перевірити» QR, read live and stamped with the moment it was checked. Any
/// failure — a forged or expired token, a person who may no longer share — is the same not-found.
/// </summary>
public sealed record ReadCheckedCardQuery(string Token) : IRequest<ServiceResult<PublicCardDto>>;

internal sealed class ReadCheckedCardQueryHandler : IRequestHandler<ReadCheckedCardQuery, ServiceResult<PublicCardDto>>
{
    private readonly MemberCardService _cards;
    private readonly ICardTokenService _signer;
    private readonly TimeProvider _time;

    public ReadCheckedCardQueryHandler(MemberCardService cards, ICardTokenService signer, TimeProvider time)
    {
        _cards = cards;
        _signer = signer;
        _time = time;
    }

    public async Task<ServiceResult<PublicCardDto>> Handle(ReadCheckedCardQuery request, CancellationToken cancellationToken)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        if (_signer.Read(request.Token, now) is not { } memberKey)
        {
            return MemberErrors.NoCard<PublicCardDto>();
        }

        var allowance = await _cards.AllowanceAsync(memberKey, cancellationToken);
        return allowance.MayShare
            ? await _cards.SharedAsync(memberKey, allowance, now, cancellationToken)
            : MemberErrors.NoCard<PublicCardDto>();
    }
}

/// <summary>
/// The card behind a permanent link; not-found once the link is off or no longer allowed, and a link
/// no longer allowed is dropped then and there.
/// </summary>
public sealed record ReadLinkedCardQuery(string Token) : IRequest<ServiceResult<PublicCardDto>>;

internal sealed class ReadLinkedCardQueryHandler : IRequestHandler<ReadLinkedCardQuery, ServiceResult<PublicCardDto>>
{
    private readonly MemberCardService _cards;
    private readonly IUnitOfWork _unitOfWork;

    public ReadLinkedCardQueryHandler(MemberCardService cards, IUnitOfWork unitOfWork)
    {
        _cards = cards;
        _unitOfWork = unitOfWork;
    }

    public async Task<ServiceResult<PublicCardDto>> Handle(ReadLinkedCardQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Token) || request.Token.Length > 64
            || await _unitOfWork.MemberCardShares.GetByLinkTokenAsync(request.Token, cancellationToken) is not { } share)
        {
            return MemberErrors.NoCard<PublicCardDto>();
        }

        var allowance = await _cards.AllowanceAsync(share.MemberKey, cancellationToken);
        if (!allowance.MayLink)
        {
            await _cards.ForgetLinkAsync(share, cancellationToken);
            return MemberErrors.NoCard<PublicCardDto>();
        }

        return await _cards.SharedAsync(share.MemberKey, allowance, null, cancellationToken);
    }
}

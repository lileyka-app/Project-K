using ProjectK.BusinessLogic.Modules.MemberModule.Services;
using ProjectK.Common.Dtos.MemberModule;

namespace ProjectK.BusinessLogic.Modules.MemberModule.Features.Card;

/// <summary>Turns the permanent card link off.</summary>
public sealed record DisableMyCardLinkCommand : IRequest<ServiceResult<MyCardDto>>;

internal sealed class DisableMyCardLinkCommandHandler(
    ICurrentMember me,
    MemberCardService cards,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DisableMyCardLinkCommand, ServiceResult<MyCardDto>>
{
    private readonly ICurrentMember _me = me;

    public async Task<ServiceResult<MyCardDto>> Handle(DisableMyCardLinkCommand request, CancellationToken cancellationToken)
    {
        var me = await _me.ReadMemberAsync(cancellationToken);
        if (me is null)
        {
            return MemberErrors.NoMember<MyCardDto>();
        }

        if (await unitOfWork.MemberCardShares.GetForMemberAsync(me.Person.MemberKey, cancellationToken) is { LinkToken: not null } share)
        {
            share.LinkToken = null;
            share.LinkIssuedAtUtc = null;
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return new ServiceResult<MyCardDto>(ResultType.Success, await cards.MineAsync(me.Person.MemberKey, cancellationToken));
    }
}

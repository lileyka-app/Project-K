using ProjectK.BusinessLogic.Modules.MemberModule.Services;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.MemberModule.Features.Card;

/// <summary>Makes a permanent card link, replacing any earlier one: the old link stops working.</summary>
public sealed record IssueMyCardLinkCommand : IRequest<ServiceResult<MyCardDto>>;

internal sealed class IssueMyCardLinkCommandHandler(
    ICurrentMember me,
    MemberCardService cards,
    IUnitOfWork unitOfWork,
    TimeProvider time)
    : IRequestHandler<IssueMyCardLinkCommand, ServiceResult<MyCardDto>>
{
    private readonly ICurrentMember _me = me;

    public async Task<ServiceResult<MyCardDto>> Handle(IssueMyCardLinkCommand request, CancellationToken cancellationToken)
    {
        var me = await _me.ReadMemberAsync(cancellationToken);
        if (me is null)
        {
            return MemberErrors.NoMember<MyCardDto>();
        }

        var memberKey = me.Person.MemberKey;
        if (!(await cards.AllowanceAsync(memberKey, cancellationToken)).MayLink)
        {
            return ServiceResult<MyCardDto>.Failure(
                ResultType.Forbidden, MemberErrors.CardLinkNotAllowed, "A permanent link is not allowed for this card.");
        }

        var share = await cards.ShareOfAsync(memberKey, cancellationToken);
        share.LinkToken = SecretRules.NewToken(18);
        share.LinkIssuedAtUtc = time.GetUtcNow().UtcDateTime;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new ServiceResult<MyCardDto>(ResultType.Success, await cards.MineAsync(memberKey, cancellationToken));
    }
}

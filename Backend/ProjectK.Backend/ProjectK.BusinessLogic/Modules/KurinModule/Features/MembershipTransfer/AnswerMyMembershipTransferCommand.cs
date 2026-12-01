using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Events.KurinModule;
using ProjectK.Common.Exceptions;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.MembershipTransfer;

/// <summary>
/// The person accepts or declines a kurin's invitation. Accepting only adds a membership: nothing
/// they hold elsewhere closes.
/// </summary>
public sealed record AnswerMyMembershipTransferCommand(Guid MembershipRequestKey, bool Accept) : IRequest<ServiceResult<Unit>>;

internal sealed class AnswerMyMembershipTransferCommandHandler(
    IUnitOfWork unitOfWork,
    ICurrentMember currentMember,
    MembershipMoveService moves,
    IDomainEventPublisher events,
    ICurrentUserContext currentUser,
    IIdentityModule accessChanges,
    TimeProvider time)
    : IRequestHandler<AnswerMyMembershipTransferCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(AnswerMyMembershipTransferCommand request, CancellationToken cancellationToken)
    {
        var me = await currentMember.FindAsync(cancellationToken);
        var asked = await unitOfWork.MembershipTransfers.GetAsync(request.MembershipRequestKey, cancellationToken);
        if (me is null || asked is null || asked.FromKurinKey is not null || asked.MemberKey != me.MemberKey)
        {
            return ServiceResult<Unit>.Failure(ResultType.NotFound, KurinErrors.RequestNotFound, "No such invitation for you.");
        }

        var now = time.GetUtcNow().UtcDateTime;
        if (!asked.IsOpen(now))
        {
            return ServiceResult<Unit>.Failure(ResultType.Conflict, KurinErrors.RequestClosed, "The invitation was already answered, withdrawn or has lapsed.");
        }

        if (request.Accept)
        {
            // A senior kurin takes nobody still in УПЮ — asked before that rule, or a ступінь withdrawn since.
            var route = await moves.RouteAsync(asked.MemberKey, asked.ToKurinKey, cancellationToken);
            if (route.StillYouth)
            {
                asked.Lapse(now);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return ServiceResult<Unit>.Failure(ResultType.Conflict, KurinErrors.PersonStillYouth, "You are still in УПЮ; a senior kurin does not take you yet.");
            }

            // An invitation only adds a kurin; one into a second senior kurin lapses.
            if (!route.AlongsideAllowed)
            {
                asked.Lapse(now);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return ServiceResult<Unit>.Failure(ResultType.Conflict, KurinErrors.SecondSeniorKurin, "You already stand in a senior kurin; only a transfer takes you to another.");
            }

            asked.Close(MembershipTransferStatus.Approved, now, currentUser.UserId);
            if (await unitOfWork.Memberships.GetActiveAsync(asked.MemberKey, asked.ToKurinKey, cancellationToken) is null)
            {
                await moves.OpenAsync(me, asked.ToKurinKey, asked.MembershipKind, cancellationToken);
            }
        }
        else
        {
            asked.Close(MembershipTransferStatus.Declined, now, currentUser.UserId);
        }

        try
        {
            await events.PublishAsync(
                new MembershipTransferDecided(
                    asked.MembershipTransferKey, asked.Kind, asked.MemberKey, me.UserKey, me.FullName,
                    null, asked.ToKurinKey, request.Accept, currentUser.UserId),
                cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (StaleRowException)
        {
            return ServiceResult<Unit>.Failure(ResultType.Conflict, KurinErrors.RequestClosed, "The invitation was already answered, withdrawn or has lapsed.");
        }

        if (request.Accept && me.UserKey is { } account)
        {
            accessChanges.MarkUser(account);
        }

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

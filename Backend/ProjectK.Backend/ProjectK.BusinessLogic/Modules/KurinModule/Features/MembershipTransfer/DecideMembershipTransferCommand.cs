using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Events.KurinModule;
using ProjectK.Common.Exceptions;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.MembershipTransfer;

/// <summary>
/// The Звʼязковий of the person's kurin answers a request. Approving «перевести» closes the
/// membership here and opens one in the asking kurin in one save; approving «прийняти ще й до нас»
/// only opens the new one. Debt does not go with the person: «перевести» waits until they owe this
/// kurin nothing for quarters already behind them.
/// </summary>
public sealed record DecideMembershipTransferCommand(Guid KurinKey, Guid MembershipRequestKey, bool Approve)
    : IRequest<ServiceResult<Unit>>;

internal sealed class DecideMembershipTransferCommandHandler(
    IUnitOfWork unitOfWork,
    IMemberModule members,
    MembershipMoveService moves,
    IDomainEventPublisher events,
    ICurrentUserContext currentUser,
    IIdentityModule accessChanges,
    TimeProvider time)
    : IRequestHandler<DecideMembershipTransferCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(DecideMembershipTransferCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.KurinKey != request.KurinKey)
        {
            return ServiceResult<Unit>.Failure(ResultType.Forbidden, KurinErrors.MembershipRequestOtherKurin, "A kurin reads and answers only its own requests.");
        }

        var asked = await unitOfWork.MembershipTransfers.GetAsync(request.MembershipRequestKey, cancellationToken);
        if (asked is null || asked.FromKurinKey != request.KurinKey)
        {
            return ServiceResult<Unit>.Failure(ResultType.NotFound, KurinErrors.RequestNotFound, "No such request to this kurin.");
        }

        var now = time.GetUtcNow().UtcDateTime;
        if (!asked.IsOpen(now))
        {
            return ServiceResult<Unit>.Failure(ResultType.Conflict, KurinErrors.RequestClosed, "The request was already answered, withdrawn or has lapsed.");
        }

        var person = await members.FindAsync(asked.MemberKey, cancellationToken);
        if (person is null)
        {
            return ServiceResult<Unit>.Failure(ResultType.NotFound, KurinErrors.MemberNotFound, "No such member.");
        }

        if (request.Approve)
        {
            // Someone who has left since the request was sent — let go to another kurin, or released —
            // is no longer this kurin's to give.
            var here = await unitOfWork.Memberships.GetActiveAsync(asked.MemberKey, request.KurinKey, cancellationToken);
            if (here is null)
            {
                asked.Lapse(now);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return ServiceResult<Unit>.Failure(ResultType.Conflict, KurinErrors.MemberNotHere, "They no longer stand in this kurin.");
            }

            // A senior kurin takes nobody still in УПЮ — asked before that rule, or a ступінь withdrawn since.
            var route = await moves.RouteAsync(asked.MemberKey, asked.ToKurinKey, cancellationToken);
            if (route.StillYouth)
            {
                asked.Lapse(now);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return ServiceResult<Unit>.Failure(ResultType.Conflict, KurinErrors.PersonStillYouth, "The person is still in УПЮ; a senior kurin does not take them.");
            }

            // Asked before the one-senior-kurin rule, or into a senior kurin while they moved to another.
            if (asked.Kind == MembershipTransferKind.AlsoJoin && !route.AlongsideAllowed)
            {
                asked.Lapse(now);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return ServiceResult<Unit>.Failure(ResultType.Conflict, KurinErrors.SecondSeniorKurin, "They already stand in a senior kurin; only a transfer takes them.");
            }

            if (asked.Kind == MembershipTransferKind.Move
                && await moves.OwedToLeaveAsync(asked.MemberKey, request.KurinKey, cancellationToken) > 0)
            {
                return ServiceResult<Unit>.Failure(
                    ResultType.Conflict,
                    KurinErrors.MemberOwesDues,
                    "They owe this kurin dues; «перевести» waits until they are paid in full.");
            }

            asked.Close(MembershipTransferStatus.Approved, now, currentUser.UserId);

            if (asked.Kind == MembershipTransferKind.Move)
            {
                await moves.CloseAsync(here, person.FullName, cancellationToken);
            }

            if (await unitOfWork.Memberships.GetActiveAsync(asked.MemberKey, asked.ToKurinKey, cancellationToken) is null)
            {
                await moves.OpenAsync(person, asked.ToKurinKey, asked.MembershipKind, cancellationToken);
            }
        }
        else
        {
            asked.Close(MembershipTransferStatus.Declined, now, currentUser.UserId);
        }

        // The notices save as they are written, so a second answer given at the same time is
        // refused on whichever save comes first, before anyone hears of it.
        try
        {
            await events.PublishAsync(
                new MembershipTransferDecided(
                    asked.MembershipTransferKey, asked.Kind, asked.MemberKey, person.UserKey, person.FullName,
                    asked.FromKurinKey, asked.ToKurinKey, request.Approve, currentUser.UserId),
                cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (StaleRowException)
        {
            return ServiceResult<Unit>.Failure(ResultType.Conflict, KurinErrors.RequestClosed, "The request was already answered, withdrawn or has lapsed.");
        }

        if (request.Approve && person.UserKey is { } userKey)
        {
            accessChanges.MarkUser(userKey);
        }

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

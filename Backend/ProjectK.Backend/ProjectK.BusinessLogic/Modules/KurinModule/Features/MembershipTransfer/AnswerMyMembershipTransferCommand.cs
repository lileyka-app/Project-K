using MediatR;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Events.KurinModule;
using ProjectK.Common.Exceptions;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.MembershipTransfer;

/// <summary>
/// The person accepts or declines a kurin's invitation. Accepting only adds a membership: nothing
/// they hold elsewhere closes.
/// </summary>
public sealed record AnswerMyMembershipTransferCommand(Guid MembershipRequestKey, bool Accept) : IRequest<ServiceResult<Unit>>;

internal sealed class AnswerMyMembershipTransferCommandHandler : IRequestHandler<AnswerMyMembershipTransferCommand, ServiceResult<Unit>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentMember _currentMember;
    private readonly MembershipMoveService _moves;
    private readonly MembershipTransferOptionsService _routing;
    private readonly IDomainEventPublisher _events;
    private readonly ICurrentUserContext _currentUser;
    private readonly IAccessChangeStore _accessChanges;
    private readonly TimeProvider _time;

    public AnswerMyMembershipTransferCommandHandler(
        IUnitOfWork unitOfWork,
        ICurrentMember currentMember,
        MembershipMoveService moves,
        MembershipTransferOptionsService routing,
        IDomainEventPublisher events,
        ICurrentUserContext currentUser,
        IAccessChangeStore accessChanges,
        TimeProvider time)
    {
        _unitOfWork = unitOfWork;
        _currentMember = currentMember;
        _moves = moves;
        _routing = routing;
        _events = events;
        _currentUser = currentUser;
        _accessChanges = accessChanges;
        _time = time;
    }

    public async Task<ServiceResult<Unit>> Handle(AnswerMyMembershipTransferCommand request, CancellationToken cancellationToken)
    {
        var me = await _currentMember.FindAsync(cancellationToken);
        var asked = await _unitOfWork.MembershipTransfers.GetAsync(request.MembershipRequestKey, cancellationToken);
        if (me is null || asked is null || asked.FromKurinKey is not null || asked.MemberKey != me.MemberKey)
        {
            return ServiceResult<Unit>.Failure(ResultType.NotFound, KurinErrors.RequestNotFound, "No such invitation for you.");
        }

        var now = _time.GetUtcNow().UtcDateTime;
        if (!asked.IsOpen(now))
        {
            return ServiceResult<Unit>.Failure(ResultType.Conflict, KurinErrors.RequestClosed, "The invitation was already answered, withdrawn or has lapsed.");
        }

        if (request.Accept)
        {
            // A senior kurin takes nobody still in УПЮ — asked before that rule, or a ступінь withdrawn since.
            var route = await _routing.ResolveAsync(asked.MemberKey, asked.ToKurinKey, cancellationToken);
            if (route.StillYouth)
            {
                asked.Lapse(now);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                return ServiceResult<Unit>.Failure(ResultType.Conflict, KurinErrors.PersonStillYouth, "You are still in УПЮ; a senior kurin does not take you yet.");
            }

            // An invitation only adds a kurin; one into a second senior kurin lapses.
            if (!route.AlongsideAllowed)
            {
                asked.Lapse(now);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                return ServiceResult<Unit>.Failure(ResultType.Conflict, KurinErrors.SecondSeniorKurin, "You already stand in a senior kurin; only a transfer takes you to another.");
            }

            asked.Close(MembershipTransferStatus.Approved, now, _currentUser.UserId);
            if (await _unitOfWork.Memberships.GetActiveAsync(asked.MemberKey, asked.ToKurinKey, cancellationToken) is null)
            {
                await _moves.OpenAsync(me, asked.ToKurinKey, asked.MembershipKind, cancellationToken);
            }
        }
        else
        {
            asked.Close(MembershipTransferStatus.Declined, now, _currentUser.UserId);
        }

        try
        {
            await _events.PublishAsync(
                new MembershipTransferDecided(
                    asked.MembershipTransferKey, asked.Kind, asked.MemberKey, me.UserKey, me.FullName,
                    null, asked.ToKurinKey, request.Accept, _currentUser.UserId),
                cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (StaleRowException)
        {
            return ServiceResult<Unit>.Failure(ResultType.Conflict, KurinErrors.RequestClosed, "The invitation was already answered, withdrawn or has lapsed.");
        }

        if (request.Accept && me.UserKey is { } account)
        {
            _accessChanges.MarkUser(account);
        }

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

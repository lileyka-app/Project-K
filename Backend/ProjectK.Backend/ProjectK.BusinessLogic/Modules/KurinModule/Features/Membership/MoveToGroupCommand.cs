using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Events.KurinModule;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Rules.JournalModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Membership;

/// <summary>
/// Moves someone between гуртки inside one kurin, or takes them out of one altogether — belonging
/// to a kurin and to no гурток is a state a membership is allowed to be in.
/// </summary>
public sealed record MoveToGroupCommand(Guid MemberKey, Guid KurinKey, Guid? GroupKey)
    : IRequest<ServiceResult<Unit>>;

internal sealed class MoveToGroupCommandHandler(
    IUnitOfWork unitOfWork,
    IDomainEventPublisher events,
    IIdentityModule accessChanges,
    IMemberModule members,
    IJournalModule audit,
    ICurrentUserContext currentUser)
    : IRequestHandler<MoveToGroupCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(MoveToGroupCommand request, CancellationToken cancellationToken)
    {
        if (request.MemberKey == Guid.Empty || request.KurinKey == Guid.Empty)
        {
            return ServiceResult<Unit>.Failure(
                ResultType.BadRequest,
                KurinErrors.MembershipKeysRequired,
                "Both a member and a kurin are required.");
        }

        var membership = await unitOfWork.Memberships.GetActiveAsync(
            request.MemberKey, request.KurinKey, cancellationToken);

        if (membership is null)
        {
            return ServiceResult<Unit>.Failure(
                ResultType.NotFound, KurinErrors.NotAMember, "They do not currently belong to this kurin.");
        }

        if (membership.UserKey is { } holder && holder == currentUser.UserId)
        {
            return ServiceResult<Unit>.Failure(
                ResultType.Forbidden, KurinErrors.OwnMembership, "Nobody moves themselves between гуртки.");
        }

        string? toGroup = null;
        if (request.GroupKey.HasValue)
        {
            var group = await unitOfWork.Groups.GetByKeyAsync(request.GroupKey.Value, cancellationToken);
            if (group is null || group.KurinKey != request.KurinKey)
            {
                return ServiceResult<Unit>.Failure(
                    ResultType.BadRequest, KurinErrors.GroupNotInKurin, "That гурток does not belong to this kurin.");
            }

            toGroup = group.Name;
        }

        if (membership.GroupKey != request.GroupKey)
        {
            var fromGroup = membership.GroupKey is { } fromKey
                ? (await unitOfWork.Groups.GetByKeyAsync(fromKey, cancellationToken))?.Name
                : null;
            var person = await members.FindAsync(request.MemberKey, cancellationToken);
            await audit.RecordAsync(
                new KurinJournalEntryModel(
                    JournalArea.Membership,
                    JournalActionRules.Membership.MovedToGroup,
                    membership.MembershipKey,
                    person?.FullName ?? string.Empty,
                    request.MemberKey,
                    JournalChangeRules.Of(("group", fromGroup, toGroup)),
                    KurinKey: request.KurinKey),
                cancellationToken);
        }

        // Announced before the гурток is overwritten: whoever counts time spent in a гурток (the dues
        // ledger) has to do it while the old one is still known.
        await events.PublishAsync(
            new MembershipMovedToGroup(membership.MembershipKey, request.KurinKey, membership.GroupKey, request.GroupKey),
            cancellationToken);

        membership.GroupKey = request.GroupKey;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // What "own гурток" reaches moves with them.
        if (membership.UserKey is { } userKey)
        {
            accessChanges.MarkUser(userKey);
        }

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

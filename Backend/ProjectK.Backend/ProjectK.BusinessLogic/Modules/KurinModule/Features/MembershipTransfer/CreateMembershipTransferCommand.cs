using FluentValidation;
using MediatR;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Events.KurinModule;
using ProjectK.Common.Models.Shared;
using RequestEntity = ProjectK.Common.Entities.KurinModule.MembershipTransfer;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.MembershipTransfer;

/// <summary>
/// The asking kurin's Звʼязковий asks for a person — by the code the person handed over, or by key
/// for someone who once stood in the asking kurin. Who answers is <see cref="MembershipTransferOptionsService"/>'s:
/// the Звʼязковий of a kurin of the same line, the person themself across the youth and senior lines,
/// or nobody when they are taken in at once.
/// </summary>
/// <param name="FromKurinKey">
/// The kurin to ask, needed only when the person stands in more than one.
/// </param>
public sealed record CreateMembershipTransferCommand(
    Guid ToKurinKey,
    string? PublicId,
    Guid? MemberKey,
    MembershipTransferKind Kind,
    MembershipKind MembershipKind,
    Guid? FromKurinKey = null) : IRequest<ServiceResult<MembershipTransferSentDto>>;

internal sealed class CreateMembershipTransferCommandValidator : AbstractValidator<CreateMembershipTransferCommand>
{
    public CreateMembershipTransferCommandValidator()
    {
        RuleFor(c => c.ToKurinKey).NotEmpty();
        RuleFor(c => c.Kind).IsInEnum();
        RuleFor(c => c.MembershipKind).IsInEnum();
        RuleFor(c => c).Must(c => !string.IsNullOrWhiteSpace(c.PublicId) || c.MemberKey is { } key && key != Guid.Empty)
            .WithMessage("Either a public code or a member is required.");
    }
}

internal sealed class CreateMembershipTransferCommandHandler
    : IRequestHandler<CreateMembershipTransferCommand, ServiceResult<MembershipTransferSentDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMemberModule _members;
    private readonly MembershipMoveService _moves;
    private readonly MembershipTransferOptionsService _routing;
    private readonly IDomainEventPublisher _events;
    private readonly ICurrentUserContext _currentUser;
    private readonly IAccessChangeStore _accessChanges;
    private readonly TimeProvider _time;

    public CreateMembershipTransferCommandHandler(
        IUnitOfWork unitOfWork,
        IMemberModule members,
        MembershipMoveService moves,
        MembershipTransferOptionsService routing,
        IDomainEventPublisher events,
        ICurrentUserContext currentUser,
        IAccessChangeStore accessChanges,
        TimeProvider time)
    {
        _unitOfWork = unitOfWork;
        _members = members;
        _moves = moves;
        _routing = routing;
        _events = events;
        _currentUser = currentUser;
        _accessChanges = accessChanges;
        _time = time;
    }

    public async Task<ServiceResult<MembershipTransferSentDto>> Handle(CreateMembershipTransferCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser.KurinKey != request.ToKurinKey)
        {
            return ServiceResult<MembershipTransferSentDto>.Failure(ResultType.Forbidden, KurinErrors.MembershipRequestOtherKurin, "A kurin reads and answers only its own requests.");
        }

        var memberKey = await ResolveAsync(request, cancellationToken);
        var person = memberKey is { } key ? await _members.FindAsync(key, cancellationToken) : null;
        if (person is null)
        {
            return ServiceResult<MembershipTransferSentDto>.Failure(
                ResultType.NotFound, KurinErrors.NoSuchCode, "No one has that code.");
        }

        var standing = await _unitOfWork.Memberships.GetActiveForMemberAsync(person.MemberKey, cancellationToken);
        if (standing.Any(m => m.KurinKey == request.ToKurinKey))
        {
            return ServiceResult<MembershipTransferSentDto>.Failure(
                ResultType.Conflict, KurinErrors.AlreadyAMember, "They already belong to this kurin.");
        }

        var route = await _routing.ResolveAsync(person.MemberKey, request.ToKurinKey, cancellationToken);
        if (route.StillYouth)
        {
            return ServiceResult<MembershipTransferSentDto>.Failure(
                ResultType.BadRequest, KurinErrors.PersonStillYouth, "The person is still in УПЮ; a senior kurin does not ask for them.");
        }

        if (route.ToSenior && request.MembershipKind != MembershipKind.Youth)
        {
            return ServiceResult<MembershipTransferSentDto>.Failure(
                ResultType.BadRequest, KurinErrors.SeniorKurinTakesMembers, "A senior kurin takes people in only as members.");
        }

        if (route.JoinsAtOnce)
        {
            var joined = await _moves.OpenAsync(person, request.ToKurinKey, request.MembershipKind, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            if (joined.UserKey is { } userKey)
            {
                _accessChanges.MarkUser(userKey);
            }

            return new ServiceResult<MembershipTransferSentDto>(ResultType.Created, new MembershipTransferSentDto(null, Joined: true));
        }

        if (request.Kind == MembershipTransferKind.Move && !route.TransferAllowed)
        {
            return ServiceResult<MembershipTransferSentDto>.Failure(
                ResultType.BadRequest,
                KurinErrors.TransferAcrossLines,
                "Youth and senior kurins do not take people from each other; ask to take them in alongside.");
        }

        if (request.Kind == MembershipTransferKind.AlsoJoin && !route.AlongsideAllowed)
        {
            return ServiceResult<MembershipTransferSentDto>.Failure(
                ResultType.BadRequest,
                KurinErrors.SecondSeniorKurin,
                "They already stand in a senior kurin; ask to transfer them.");
        }

        Guid? fromKurinKey = null;
        if (!route.PersonAnswers)
        {
            if (request.FromKurinKey is { } chosen)
            {
                if (!route.AskableKurinKeys.Contains(chosen))
                {
                    return ServiceResult<MembershipTransferSentDto>.Failure(
                        ResultType.BadRequest, KurinErrors.NotInThatKurin, "That kurin does not answer for them.");
                }

                fromKurinKey = chosen;
            }
            else if (route.AskableKurinKeys.Count == 1)
            {
                fromKurinKey = route.AskableKurinKeys[0];
            }
            else
            {
                return ServiceResult<MembershipTransferSentDto>.Failure(
                    ResultType.Conflict, KurinErrors.ChooseKurin, "They stand in several kurins; say which one to ask.");
            }
        }

        var now = _time.GetUtcNow().UtcDateTime;
        var pending = await _unitOfWork.MembershipTransfers.GetPendingAsync(person.MemberKey, request.ToKurinKey, cancellationToken);
        if (pending.Any(r => r.IsOpen(now)))
        {
            return ServiceResult<MembershipTransferSentDto>.Failure(
                ResultType.Conflict, KurinErrors.RequestPending, "This kurin already waits for an answer about them.");
        }

        var created = new RequestEntity
        {
            Kind = request.Kind,
            MemberKey = person.MemberKey,
            FromKurinKey = fromKurinKey,
            ToKurinKey = request.ToKurinKey,
            MembershipKind = request.MembershipKind,
            CreatedAtUtc = now,
            CreatedByUserKey = _currentUser.UserId,
            ExpiresAtUtc = now + RequestEntity.Lifetime
        };
        _unitOfWork.MembershipTransfers.Create(created);

        await _events.PublishAsync(
            new MembershipTransferOpened(
                created.MembershipTransferKey, created.Kind, person.MemberKey, person.UserKey, person.FullName,
                fromKurinKey, request.ToKurinKey, _currentUser.UserId),
            cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new ServiceResult<MembershipTransferSentDto>(ResultType.Created, new MembershipTransferSentDto(created.MembershipTransferKey, Joined: false, route.PersonAnswers));
    }

    /// <summary>
    /// The code, or a key that once stood in the asking kurin. Any other key is refused as unknown:
    /// keys are seen on other kurins' screens, and asking by one would skip the code the person holds.
    /// </summary>
    private async Task<Guid?> ResolveAsync(CreateMembershipTransferCommand request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.PublicId))
        {
            return (await _members.FindByPublicIdAsync(request.PublicId, cancellationToken))?.MemberKey;
        }

        var memberKey = request.MemberKey!.Value;
        var stoodHere = (await _unitOfWork.Memberships.GetRecordsForMemberAsync(memberKey, cancellationToken))
            .Any(m => m.KurinKey == request.ToKurinKey);
        return stoodHere ? memberKey : null;
    }
}

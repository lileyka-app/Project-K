using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Events.KurinModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Options.KurinModule;
using ProjectK.Common.Rules.KurinModule;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.BranchRequest;

/// <summary>
/// A senior kurin asks the administrators to change its гілки to the ones named here. A kurin keeps
/// one request open: sending another replaces it.
/// </summary>
/// <param name="UspNumber">The wanted number in УСП; null leaves the kurin out of УСП.</param>
/// <param name="UpsNumber">The wanted number in УПС; null leaves the kurin out of УПС.</param>
public sealed record SubmitUladChangeCommand(Guid KurinKey, int? UspNumber, int? UpsNumber, string? Note)
    : IRequest<ServiceResult<UladChangeDto>>;

internal sealed class SubmitUladChangeCommandHandler
    : IRequestHandler<SubmitUladChangeCommand, ServiceResult<UladChangeDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserContext _currentUser;
    private readonly UserManager<AppUser> _userManager;
    private readonly IDomainEventPublisher _events;
    private readonly KurinNumberOptions _numbers;

    public SubmitUladChangeCommandHandler(
        IUnitOfWork unitOfWork,
        ICurrentUserContext currentUser,
        UserManager<AppUser> userManager,
        IDomainEventPublisher events,
        IOptions<KurinNumberOptions> numbers)
    {
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _userManager = userManager;
        _events = events;
        _numbers = numbers.Value;
    }

    public async Task<ServiceResult<UladChangeDto>> Handle(SubmitUladChangeCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not Guid userKey)
        {
            return ServiceResult<UladChangeDto>.Failure(ResultType.Unauthorized, KurinErrors.Unauthorized, "Sign in to send a request.");
        }

        var kurin = await _unitOfWork.Kurins.GetByKeyAsync(request.KurinKey, cancellationToken);
        if (kurin is null)
        {
            return ServiceResult<UladChangeDto>.Failure(ResultType.NotFound, KurinErrors.KurinNotFound, "Kurin not found.");
        }

        // A УПЮ kurin has one number it sets in its own settings; гілки change only for the older ones.
        if (!KurinUladSetRules.IsSenior(kurin.Branch))
        {
            return ServiceResult<UladChangeDto>.Failure(ResultType.BadRequest, KurinErrors.NotSeniorKurin, "Only a УСП or УПС kurin changes its гілки by request.");
        }

        var wanted = new UladChange
        {
            KurinKey = kurin.KurinKey,
            RequestedByUserKey = userKey,
            UspNumber = request.UspNumber,
            UpsNumber = request.UpsNumber,
            Note = TextRules.TrimOrNull(request.Note),
            RequestedAtUtc = DateTime.UtcNow
        };

        if (Refusal(kurin, wanted) is { } refused)
        {
            return refused;
        }

        foreach (var numbering in wanted.WantedUlads)
        {
            if (await _unitOfWork.Kurins.IsNumberTakenAsync(kurin.KraiCode, numbering.Branch, numbering.Number!.Value, kurin.KurinKey, cancellationToken))
            {
                return ServiceResult<UladChangeDto>.Failure(ResultType.Conflict, KurinErrors.KurinNumberTaken, "A kurin with this number already exists in this край.");
            }
        }

        var open = await _unitOfWork.UladChanges.GetPendingForKurinAsync(kurin.KurinKey, cancellationToken);
        if (open is not null)
        {
            _unitOfWork.UladChanges.Delete(open, cancellationToken);
        }

        _unitOfWork.UladChanges.Create(wanted, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var requester = await _userManager.FindByIdAsync(userKey.ToString());
        var requesterName = requester is null ? null : NameRules.FirstLast(requester.FirstName, requester.LastName);
        var current = KurinUladRules.DescribeSenior(kurin.Numbering);
        await _events.PublishAsync(
            new UladChangeSubmitted(
                wanted.UladChangeKey,
                kurin.KurinKey,
                kurin.NamedAfter is null ? current : $"«{kurin.NamedAfter}» · {current}",
                KurinUladRules.DescribeSenior(wanted.WantedUlads),
                userKey),
            cancellationToken);

        return new ServiceResult<UladChangeDto>(ResultType.Created, wanted.ToDto(kurin, requesterName));
    }

    private ServiceResult<UladChangeDto>? Refusal(Common.Entities.KurinModule.Kurin kurin, UladChange wanted)
    {
        if (wanted.Note?.Length > UladChange.NoteMaxLength)
        {
            return ServiceResult<UladChangeDto>.Failure(ResultType.BadRequest, KurinErrors.NoteTooLong, $"A note is up to {UladChange.NoteMaxLength} characters.");
        }

        var branches = wanted.WantedUlads;
        if (branches.Count == 0)
        {
            return ServiceResult<UladChangeDto>.Failure(ResultType.BadRequest, KurinUladSetRules.InvalidCode, "A senior kurin keeps at least one гілка.");
        }

        if (branches.Any(b => !_numbers.IsAllowed(b.Number!.Value)))
        {
            return ServiceResult<UladChangeDto>.Failure(
                ResultType.BadRequest,
                KurinErrors.KurinNumberOutOfRange,
                _numbers.OutOfRangeMessage);
        }

        if (branches.SequenceEqual(kurin.Numbering))
        {
            return ServiceResult<UladChangeDto>.Failure(ResultType.BadRequest, KurinErrors.NothingToChange, "The kurin already has these гілки and numbers.");
        }

        return null;
    }

}

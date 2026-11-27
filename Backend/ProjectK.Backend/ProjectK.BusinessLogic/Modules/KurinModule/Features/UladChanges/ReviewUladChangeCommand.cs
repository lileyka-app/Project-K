using MediatR;
using ProjectK.BusinessLogic.Shared.Rules;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Events.KurinModule;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.JournalModule;
using ProjectK.Common.Rules.KurinModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.UladChanges;

/// <summary>
/// An administrator settles a kurin's request to change its гілки. Approving gives the kurin exactly
/// the гілки it asked for, provided each number is still free in its гілка of the край.
/// </summary>
public sealed record ReviewUladChangeCommand(Guid KurinBranchRequestKey, bool Approve) : IRequest<ServiceResult<Unit>>;

internal sealed class ReviewUladChangeCommandHandler : IRequestHandler<ReviewUladChangeCommand, ServiceResult<Unit>>
{
    /// <summary>What the kurin's journal calls the change.</summary>
    public const string Label = "Улади й числа";

    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserContext _currentUser;
    private readonly IJournalModule _audit;
    private readonly IDomainEventPublisher _events;
    private readonly IBackendCacheService _cache;

    public ReviewUladChangeCommandHandler(
        IUnitOfWork unitOfWork,
        ICurrentUserContext currentUser,
        IJournalModule audit,
        IDomainEventPublisher events,
        IBackendCacheService cache)
    {
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _audit = audit;
        _events = events;
        _cache = cache;
    }

    public async Task<ServiceResult<Unit>> Handle(ReviewUladChangeCommand request, CancellationToken cancellationToken)
    {
        var pending = await _unitOfWork.UladChanges.GetByKeyAsync(request.KurinBranchRequestKey, cancellationToken);
        if (pending is null || pending.Status != UladChangeStatus.Pending)
        {
            return ServiceResult<Unit>.Failure(ResultType.NotFound, KurinErrors.KurinBranchRequestNotFound, "There is no such request waiting.");
        }

        var kurin = await _unitOfWork.Kurins.GetByKeyAsync(pending.KurinKey, cancellationToken);
        if (kurin is null)
        {
            return ServiceResult<Unit>.Failure(ResultType.NotFound, KurinErrors.KurinNotFound, "Kurin not found.");
        }

        // The settlement and the change it makes commit together; disposing the transaction without a
        // commit takes both back.
        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
        var status = request.Approve ? UladChangeStatus.Approved : UladChangeStatus.Rejected;

        if (request.Approve)
        {
            foreach (var numbering in pending.WantedUlads)
            {
                if (await _unitOfWork.Kurins.IsNumberTakenAsync(kurin.KraiCode, numbering.Branch, numbering.Number!.Value, kurin.KurinKey, cancellationToken))
                {
                    return ServiceResult<Unit>.Failure(ResultType.Conflict, KurinErrors.KurinNumberTaken, "A kurin with this number already exists in this край.");
                }
            }

            var before = KurinUladRules.DescribeSenior(kurin.Numbering);
            kurin.SetUlads(pending.WantedUlads);
            _unitOfWork.Kurins.Update(kurin, cancellationToken);
            await _audit.RecordAsync(
                new KurinJournalEntryModel(
                    JournalArea.Settings,
                    JournalActionRules.Settings.KurinChanged,
                    kurin.KurinKey,
                    Label,
                    Changes: JournalChangeRules.Of(("branches", before, KurinUladRules.DescribeSenior(kurin.Numbering))),
                    KurinKey: kurin.KurinKey),
                cancellationToken);
        }

        if (!await _unitOfWork.UladChanges.TrySettleAsync(pending.UladChangeKey, status, _currentUser.UserId, DateTime.UtcNow, cancellationToken))
        {
            return ServiceResult<Unit>.Failure(ResultType.Conflict, KurinErrors.KurinBranchRequestAlreadySettled, "Someone settled this request a moment ago.");
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        pending.Status = status;

        if (request.Approve)
        {
            _cache.Invalidate(BackendCacheRules.KurinReads);
        }

        await _events.PublishAsync(
            new UladChangeReviewed(
                pending.UladChangeKey,
                kurin.KurinKey,
                request.Approve,
                KurinUladRules.DescribeSenior(request.Approve ? kurin.Numbering : pending.WantedUlads),
                pending.RequestedByUserKey,
                _currentUser.UserId),
            cancellationToken);
        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }

}

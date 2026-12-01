using ProjectK.BusinessLogic.Modules.DuesModule.Rules;
using ProjectK.BusinessLogic.Modules.DuesModule.Services;
using ProjectK.Common.Contracts.DuesModule;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Features.Kurin;

/// <summary>
/// The курінний скарбник confirms that a гурток's transfer arrived — or takes the confirmation back.
/// Until it is confirmed the money is in transit: out of the гурток's box, not yet in the kurin's.
/// </summary>
public sealed record SetDuesTransferReceivedCommand(Guid KurinKey, Guid EntryKey, bool IsReceived) : IRequest<ServiceResult<Unit>>;

internal sealed class SetDuesTransferReceivedCommandHandler(
    DuesAccessService access,
    IUnitOfWork dues,
    ICurrentUserContext currentUser,
    TimeProvider time)
    : IRequestHandler<SetDuesTransferReceivedCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(SetDuesTransferReceivedCommand request, CancellationToken cancellationToken)
    {
        if (access.Refuse<Unit>(request.KurinKey) is { } refused)
        {
            return refused;
        }

        var transfer = await access.TransferAsync(request.KurinKey, request.EntryKey, cancellationToken);
        if (transfer is null)
        {
            return ServiceResult<Unit>.Failure(ResultType.NotFound, DuesErrors.TransferNotFound, "There is no such transfer to this kurin.");
        }

        if (transfer.ReceivedAtUtc.HasValue == request.IsReceived)
        {
            return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
        }

        var now = time.GetUtcNow().UtcDateTime;
        transfer.ReceivedAtUtc = request.IsReceived ? now : null;
        transfer.ReceivedByUserKey = request.IsReceived ? currentUser.UserId : null;
        DuesEntryRules.Record(transfer, request.IsReceived ? DuesEntryRules.Received : DuesEntryRules.Unreceived, currentUser.UserId, now);
        await dues.SaveChangesAsync(cancellationToken);

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

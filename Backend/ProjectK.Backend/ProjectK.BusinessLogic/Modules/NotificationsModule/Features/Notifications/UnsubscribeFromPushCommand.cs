namespace ProjectK.BusinessLogic.Modules.NotificationsModule.Features.Notifications;

/// <summary>Forgets one of the caller's devices. Idempotent: an unknown endpoint is already forgotten.</summary>
public sealed record UnsubscribeFromPushCommand(string Endpoint) : IRequest<ServiceResult<bool>>;

internal sealed class UnsubscribeFromPushCommandHandler(IUnitOfWork unitOfWork, ICurrentUserContext currentUserContext)
    : IRequestHandler<UnsubscribeFromPushCommand, ServiceResult<bool>>
{
    public async Task<ServiceResult<bool>> Handle(UnsubscribeFromPushCommand request, CancellationToken cancellationToken)
    {
        if (!currentUserContext.UserId.HasValue)
        {
            return ServiceResult<bool>.Failure(ResultType.Unauthorized, NotificationsErrors.Unauthorized, "No one is signed in.");
        }

        var device = await unitOfWork.WebPushSubscriptions.GetByEndpointAsync(request.Endpoint, cancellationToken);
        // Somebody else's device is not the caller's to forget; the answer is the same either way.
        if (device is null || device.UserKey != currentUserContext.UserId.Value)
        {
            return new ServiceResult<bool>(ResultType.Success, false);
        }

        unitOfWork.WebPushSubscriptions.Delete(device, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new ServiceResult<bool>(ResultType.Success, true);
    }
}

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Duties;

/// <summary>Brings hidden duties back to the person's «Справи»: the one under <see cref="Key"/>, or every one when it is null.</summary>
public sealed record RestoreDutiesCommand(string? Key) : IRequest<ServiceResult<Unit>>;

internal sealed class RestoreDutiesCommandHandler(
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser)
    : IRequestHandler<RestoreDutiesCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(RestoreDutiesCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userKey || userKey == Guid.Empty)
        {
            return IdentityErrors.SignInRequired<Unit>();
        }

        var key = string.IsNullOrWhiteSpace(request.Key) ? null : request.Key;
        foreach (var dismissal in await unitOfWork.DismissedDuties.GetToChangeAsync(userKey, key, cancellationToken))
        {
            unitOfWork.DismissedDuties.Delete(dismissal, cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

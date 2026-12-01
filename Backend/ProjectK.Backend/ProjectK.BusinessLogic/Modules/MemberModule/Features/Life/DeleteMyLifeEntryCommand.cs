namespace ProjectK.BusinessLogic.Modules.MemberModule.Features.Life;

public sealed record DeleteMyLifeEntryCommand(Guid Key) : IRequest<ServiceResult<Unit>>;

internal sealed class DeleteMyLifeEntryCommandHandler(
    ICurrentMember owner,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteMyLifeEntryCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(DeleteMyLifeEntryCommand request, CancellationToken cancellationToken)
    {
        if (await owner.MemberKeyAsync(cancellationToken) is not { } memberKey)
        {
            return ServiceResult<Unit>.Failure(ResultType.Forbidden, MemberErrors.NoOwnCard, "No person stands behind this account.");
        }

        if (await unitOfWork.MemberLifeEntries.GetOwnAsync(memberKey, request.Key, cancellationToken) is not { } entry)
        {
            return ServiceResult<Unit>.Failure(ResultType.NotFound, MemberErrors.LifeEntryNotFound, "No such entry in your life story.");
        }

        unitOfWork.MemberLifeEntries.Delete(entry, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

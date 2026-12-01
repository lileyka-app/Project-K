namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.PlanningSession;

/// <summary>
/// Withdraws a planning session. Answers with a line of plain text, which both clients read as text
/// and ignore; it stays so the reply does not change under them.
/// </summary>
public sealed record DeletePlanningSessionCommand(Guid planningSessionKey) : IRequest<ServiceResult<string>>;

internal sealed class DeletePlanningSessionCommandHandler(
    IUnitOfWork uow)
    : IRequestHandler<DeletePlanningSessionCommand, ServiceResult<string>>
{
    public async Task<ServiceResult<string>> Handle(DeletePlanningSessionCommand request, CancellationToken cancellationToken)
    {
        var session = await uow.PlanningSessions.GetByKeyAsync(request.planningSessionKey, cancellationToken);
        if (session == null)
        {
            return ServiceResult<string>.Failure(Common.Enums.Shared.ResultType.NotFound, KurinErrors.PlanningSessionNotFound, "Planning session was not found.");
        }
        uow.PlanningSessions.Delete(session, cancellationToken);
        await uow.SaveChangesAsync(cancellationToken);
        return new ServiceResult<string>(Common.Enums.Shared.ResultType.Success, "Planning deleted successfully");
    }
}

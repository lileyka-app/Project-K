using ProjectK.BusinessLogic.Modules.KurinModule.Models;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Optimization.Abstractions;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.PlanningSession;

public sealed class CreatePlanningSessionCommand : IRequest<ServiceResult<Guid>>
{
    public string Name { get; set; } = string.Empty;
    public Guid KurinKey { get; set; }
    public DateTime SearchStart { get; set; }
    public DateTime SearchEnd { get; set; }
    public int DurationDays { get; set; }
    public List<ParticipantRequest> Participants { get; set; } = [];
}

internal sealed class CreatePlanningSessionCommandHandler(
    IUnitOfWork uow,
    IOptimizer optimizer,
    ICurrentUserContext currentUserContext)
    : IRequestHandler<CreatePlanningSessionCommand, ServiceResult<Guid>>
{
    public async Task<ServiceResult<Guid>> Handle(CreatePlanningSessionCommand request, CancellationToken cancellationToken)
    {
        var session = request.ToEntity();
        session.CreatedByUserKey = currentUserContext.UserId;

        var problem = new CampDateProblemModel(
            session.SearchStart,
            session.SearchEnd,
            session.DurationDays,
            session.Participants.ToList()
        );

        var result = optimizer.Solve(problem, wolves: 40, iterations: 100);

        var bestStartDate = problem.PositionToDate(result.BestPosition);

        session.OptimalStartDate = bestStartDate;
        session.OptimalEndDate = bestStartDate.AddDays(session.DurationDays);
        session.ConflictScore = result.BestFitness;
        session.IsCalculated = true;

        uow.PlanningSessions.Create(session, cancellationToken);

        await uow.SaveChangesAsync(cancellationToken);

        return new ServiceResult<Guid>(ResultType.Success, session.PlanningSessionKey);
    }
}

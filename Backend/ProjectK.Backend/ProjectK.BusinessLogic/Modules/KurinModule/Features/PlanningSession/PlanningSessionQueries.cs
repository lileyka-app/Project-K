using ProjectK.BusinessLogic.Modules.KurinModule.Rules;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Dtos.KurinModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.PlanningSession;

public sealed record GetPlanningSessionByKeyQuery(Guid entityKey) : IRequest<ServiceResult<PlanningSessionDto>>;

internal sealed class GetPlanningSessionByKeyQueryHandler(
    IUnitOfWork uow,
    ICurrentUserContext currentUser)
    : IRequestHandler<GetPlanningSessionByKeyQuery, ServiceResult<PlanningSessionDto>>
{
    public async Task<ServiceResult<PlanningSessionDto>> Handle(GetPlanningSessionByKeyQuery request, CancellationToken cancellationToken)
    {
        var entity = await uow.PlanningSessions.GetByKeyWithDetailsAsync(request.entityKey, cancellationToken);

        if (entity == null)
        {
            return ServiceResult<PlanningSessionDto>.Failure(ResultType.NotFound, KurinErrors.PlanningSessionNotFound, "Planning session was not found.");
        }

        var dto = entity.ToDto(KurinAccessRules.CanDeletePlanningSession(currentUser, entity.CreatedByUserKey));
        return new ServiceResult<PlanningSessionDto>(ResultType.Success, dto);
    }
}

public sealed record GetPlanningSessionsQuery(Guid kurinKey) : IRequest<ServiceResult<IEnumerable<PlanningSessionDto>>>;

internal sealed class GetPlanningSessionsQueryHandler(
    IUnitOfWork uow,
    ICurrentUserContext currentUser)
    : IRequestHandler<GetPlanningSessionsQuery, ServiceResult<IEnumerable<PlanningSessionDto>>>
{
    public async Task<ServiceResult<IEnumerable<PlanningSessionDto>>> Handle(GetPlanningSessionsQuery request, CancellationToken cancellationToken)
    {
        var entities = (await uow.PlanningSessions.GetAllByKurinKeyAsync(request.kurinKey, cancellationToken)).ToList();
        var dtos = entities
            .Select(entity => entity.ToDto(KurinAccessRules.CanDeletePlanningSession(currentUser, entity.CreatedByUserKey)))
            .ToList();

        return new ServiceResult<IEnumerable<PlanningSessionDto>>(ResultType.Success, dtos);
    }
}

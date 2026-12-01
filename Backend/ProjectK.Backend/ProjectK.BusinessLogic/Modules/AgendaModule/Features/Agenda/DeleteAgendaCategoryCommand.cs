namespace ProjectK.BusinessLogic.Modules.AgendaModule.Features.Agenda;

/// <summary>
/// Removes an event group. Items that referenced it keep their dates and simply become uncategorised
/// (the FK is set to null), so deleting a group never deletes its history. Gated to Зв'язковий.
/// </summary>
public sealed record DeleteAgendaCategoryCommand(Guid AgendaCategoryKey, Guid KurinKey) : IRequest<ServiceResult<Unit>>;

internal sealed class DeleteAgendaCategoryCommandHandler(
    IUnitOfWork uow)
    : IRequestHandler<DeleteAgendaCategoryCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(DeleteAgendaCategoryCommand request, CancellationToken cancellationToken)
    {
        var category = await uow.AgendaCategories.GetByKeyAsync(request.AgendaCategoryKey, cancellationToken);
        if (category is null)
        {
            return ServiceResult<Unit>.Failure(ResultType.NotFound, AgendaErrors.CategoryNotFound, "Event group was not found.");
        }

        if (category.KurinKey != request.KurinKey)
        {
            return ServiceResult<Unit>.Failure(ResultType.Forbidden, AgendaErrors.CategoryOtherKurin, "Event group belongs to a different kurin.");
        }

        // The item→category FK is NoAction, so detach any events from this group before removing it.
        await uow.AgendaItems.ClearCategoryAsync(category.AgendaCategoryKey, cancellationToken);

        uow.AgendaCategories.Delete(category, cancellationToken);
        await uow.SaveChangesAsync(cancellationToken);

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

using ProjectK.BusinessLogic.Shared.Rules;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Events.KurinModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Kurin;

public sealed class DeleteKurinCommand : IRequest<ServiceResult<Unit>>
{
    public Guid KurinKey { get; set; }
    public DeleteKurinCommand(Guid kurinKey)
    {
        KurinKey = kurinKey;
    }
}

internal sealed class DeleteKurinCommandHandler(
    IUnitOfWork unitOfWork,
    IBackendCacheService cache,
    IDomainEventPublisher events)
    : IRequestHandler<DeleteKurinCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(DeleteKurinCommand request, CancellationToken cancellationToken)
    {
        if (request.KurinKey == Guid.Empty)
        {
            return ServiceResult<Unit>.Failure(
                ResultType.BadRequest,
                KurinErrors.KurinKeyRequired,
                "KurinKey cannot be empty.");
        }

        var existing = await unitOfWork.Kurins.GetByKeyAsync(request.KurinKey, cancellationToken);

        if (existing is null)
        {
            return ServiceResult<Unit>.Failure(
                ResultType.NotFound,
                KurinErrors.KurinNotFound,
                $"Kurin with key {request.KurinKey} not found.");
        }

        // The people stay. This is what the release is for: a kurin closing is something that
        // happens to a kurin, not to the person who belonged to it, and everything they earned —
        // levels, вмілості, probes, awards, перестороги — is theirs and stays with them, stamped
        // with the kurin it happened in. They simply end up belonging nowhere, until someone
        // takes them into another kurin.
        //
        // What the database will not clear itself: offices are NO ACTION against both the kurin
        // and its гуртки, and the гуртки's own cascade is refused while an office still points at
        // one, so the kurin module removes them, and the memberships with them. Everything else —
        // гуртки, agenda with its assignments, planning sessions, mentor assignments — cascades.
        await events.PublishAsync(new KurinDeleted(request.KurinKey), cancellationToken);

        unitOfWork.Kurins.Delete(existing, cancellationToken);

        var changes = await unitOfWork.SaveChangesAsync(cancellationToken);

        if (changes <= 0)
        {
            return ServiceResult<Unit>.Failure(
                ResultType.InternalServerError,
                KurinErrors.KurinDeleteFailed,
                "Failed to delete Kurin due to internal error.");
        }

        cache.Invalidate(BackendCacheRules.KurinReads);
        cache.Invalidate(BackendCacheRules.GroupReads);

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

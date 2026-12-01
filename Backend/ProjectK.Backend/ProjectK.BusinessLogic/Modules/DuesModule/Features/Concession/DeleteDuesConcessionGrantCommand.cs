using ProjectK.BusinessLogic.Modules.DuesModule.Services;
using ProjectK.Common.Contracts.DuesModule;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Features.Concession;

/// <summary>Removes a пільга given by mistake, with what it took off the quarters it covered.</summary>
public sealed record DeleteDuesConcessionGrantCommand(Guid BoxKey, Guid GrantKey) : IRequest<ServiceResult<Unit>>;

internal sealed class DeleteDuesConcessionGrantCommandHandler(
    IUnitOfWork dues,
    DuesConcessionGrantService grants)
    : IRequestHandler<DeleteDuesConcessionGrantCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(DeleteDuesConcessionGrantCommand request, CancellationToken cancellationToken)
    {
        var (grant, failure) = await grants.OpenAsync(request.BoxKey, request.GrantKey, cancellationToken);
        if (grant is null)
        {
            return failure!;
        }

        dues.DuesConcessionGrants.Delete(grant, cancellationToken);
        await dues.SaveChangesAsync(cancellationToken);
        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

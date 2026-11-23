using MediatR;
using ProjectK.BusinessLogic.Modules.DuesModule.Services;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Features.Concession;

/// <summary>Removes a пільга given by mistake, with what it took off the quarters it covered.</summary>
public sealed record DeleteDuesConcessionGrantCommand(Guid BoxKey, Guid GrantKey) : IRequest<ServiceResult<Unit>>;

internal sealed class DeleteDuesConcessionGrantCommandHandler : IRequestHandler<DeleteDuesConcessionGrantCommand, ServiceResult<Unit>>
{
    private readonly DuesAccessService _access;
    private readonly IUnitOfWork _dues;
    private readonly IMembershipDirectory _memberships;
    private readonly DuesConcessionGrantService _grants;

    public DeleteDuesConcessionGrantCommandHandler(DuesAccessService access, IUnitOfWork dues, IMembershipDirectory memberships, DuesConcessionGrantService grants)
    {
        _access = access;
        _dues = dues;
        _memberships = memberships;
        _grants = grants;
    }

    public async Task<ServiceResult<Unit>> Handle(DeleteDuesConcessionGrantCommand request, CancellationToken cancellationToken)
    {
        var (grant, failure) = await _grants.OpenAsync(request.BoxKey, request.GrantKey, cancellationToken);
        if (grant is null)
        {
            return failure!;
        }

        _dues.DuesConcessionGrants.Delete(grant, cancellationToken);
        await _dues.SaveChangesAsync(cancellationToken);
        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

using MediatR;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.DuesModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Services;

/// <summary>The checks every change to a granted пільга makes before it touches the grant.</summary>
internal sealed class DuesConcessionGrantService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly DuesAccessService _access;
    private readonly IMembershipDirectory _memberships;

    public DuesConcessionGrantService(IUnitOfWork unitOfWork, DuesAccessService access, IMembershipDirectory memberships)
    {
        _unitOfWork = unitOfWork;
        _access = access;
        _memberships = memberships;
    }

    /// <summary>Whether the person already holds this пільга in any of the quarters from..to, leaving out one grant.</summary>
    public async Task<bool> OverlapsAsync(
        Guid kurinKey, Guid membershipKey, string concessionKey, int from, int? to, Guid? except, CancellationToken cancellationToken)
    {
        return (await _unitOfWork.DuesConcessionGrants.GetForKurinAsync(kurinKey, cancellationToken))
            .Any(g => g.MembershipKey == membershipKey
                && g.ConcessionKey == concessionKey
                && g.DuesConcessionGrantKey != except
                && g.FromQuarter <= (to ?? int.MaxValue)
                && from <= (g.ToQuarter ?? int.MaxValue));
    }

    /// <summary>The grant, when it belongs to someone who stands in the гурток the caller keeps.</summary>
    public async Task<(DuesConcessionGrant? Grant, ServiceResult<Unit>? Failure)> OpenAsync(
        Guid boxKey,
        Guid grantKey,
        CancellationToken cancellationToken)
    {
        var (group, failure) = await _access.OpenCashBoxAsync<Unit>(boxKey, cancellationToken);
        if (group is null)
        {
            return (null, failure);
        }

        var grant = await _unitOfWork.DuesConcessionGrants.GetForUpdateAsync(grantKey, cancellationToken);
        var membership = grant is null || grant.KurinKey != group.KurinKey
            ? null
            : (await _memberships.GetInKurinAsync(group.KurinKey, cancellationToken)).FirstOrDefault(m => m.MembershipKey == grant.MembershipKey);
        if (grant is null || membership is null || membership.GroupKey != group.GroupKey)
        {
            return (null, ServiceResult<Unit>.Failure(ResultType.NotFound, DuesErrors.GrantNotFound, "There is no such пільга in this гурток."));
        }

        return (grant, null);
    }
}

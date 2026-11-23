using FluentValidation;
using MediatR;
using ProjectK.BusinessLogic.Modules.DuesModule.Rules;
using ProjectK.BusinessLogic.Modules.DuesModule.Services;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.DuesModule.Requests;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Features.Concession;

/// <summary>Sets when a given пільга ends, or why it was given. Ending it is how it is taken away.</summary>
public sealed record UpdateDuesConcessionGrantCommand(Guid BoxKey, Guid GrantKey, UpdateDuesConcessionGrantRequest Request)
    : IRequest<ServiceResult<Unit>>;

internal sealed class UpdateDuesConcessionGrantCommandValidator : AbstractValidator<UpdateDuesConcessionGrantCommand>
{
    public UpdateDuesConcessionGrantCommandValidator()
    {
        RuleFor(c => c.GrantKey).NotEmpty();
        RuleFor(c => c.Request.ToQuarter!.Number).InclusiveBetween(1, 4).When(c => c.Request.ToQuarter is not null);
        RuleFor(c => c.Request.ToQuarter!.Year).InclusiveBetween(2000, 2100).When(c => c.Request.ToQuarter is not null);
        RuleFor(c => c.Request.Reason).MaximumLength(500);
    }
}

internal sealed class UpdateDuesConcessionGrantCommandHandler : IRequestHandler<UpdateDuesConcessionGrantCommand, ServiceResult<Unit>>
{
    private readonly DuesAccessService _access;
    private readonly IUnitOfWork _dues;
    private readonly IMembershipDirectory _memberships;
    private readonly ICurrentUserContext _currentUser;
    private readonly DuesConcessionGrantService _grants;

    public UpdateDuesConcessionGrantCommandHandler(
        DuesAccessService access,
        IUnitOfWork dues,
        IMembershipDirectory memberships,
        ICurrentUserContext currentUser, DuesConcessionGrantService grants)
    {
        _access = access;
        _dues = dues;
        _memberships = memberships;
        _currentUser = currentUser;
        _grants = grants;
    }

    public async Task<ServiceResult<Unit>> Handle(UpdateDuesConcessionGrantCommand request, CancellationToken cancellationToken)
    {
        var (grant, failure) = await _grants.OpenAsync(request.BoxKey, request.GrantKey, cancellationToken);
        if (grant is null)
        {
            return failure!;
        }

        var to = DuesConcessionGrantRules.Index(request.Request.ToQuarter);
        if (to < grant.FromQuarter)
        {
            return ServiceResult<Unit>.Failure(ResultType.BadRequest, DuesErrors.EndsBeforeStart, "A пільга cannot end before it starts.");
        }

        // A later end may run into another grant of the same пільга, as a new grant would.
        if (await _grants.OverlapsAsync(grant.KurinKey, grant.MembershipKey, grant.ConcessionKey, grant.FromQuarter, to, grant.DuesConcessionGrantKey, cancellationToken))
        {
            return ServiceResult<Unit>.Failure(ResultType.Conflict, DuesErrors.ConcessionOverlaps, "This пільга already applies in those quarters.");
        }

        grant.ToQuarter = to;
        grant.Reason = TextRules.TrimOrNull(request.Request.Reason);
        grant.SetByUserKey = _currentUser.UserId;
        grant.UpdatedDate = DateTime.UtcNow;
        await _dues.SaveChangesAsync(cancellationToken);

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

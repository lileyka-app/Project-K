using FluentValidation;
using MediatR;
using ProjectK.BusinessLogic.Modules.DuesModule.Services;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.DuesModule.Requests;
using ProjectK.Common.Entities.DuesModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.DuesModule;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Features.Concession;

/// <summary>Switches a person's пільга on or off from a quarter on. Earlier quarters keep what they had.</summary>
public sealed record SetDuesConcessionCommand(Guid BoxKey, Guid MembershipKey, SetDuesConcessionRequest Request)
    : IRequest<ServiceResult<Unit>>;

internal sealed class SetDuesConcessionCommandValidator : AbstractValidator<SetDuesConcessionCommand>
{
    public SetDuesConcessionCommandValidator()
    {
        RuleFor(c => c.MembershipKey).NotEmpty();
        RuleFor(c => c.Request.FromQuarter.Number).InclusiveBetween(1, 4);
        RuleFor(c => c.Request.FromQuarter.Year).InclusiveBetween(2000, 2100);
    }
}

internal sealed class SetDuesConcessionCommandHandler : IRequestHandler<SetDuesConcessionCommand, ServiceResult<Unit>>
{
    private readonly DuesAccessService _access;
    private readonly IUnitOfWork _dues;
    private readonly IMembershipDirectory _memberships;
    private readonly ICurrentUserContext _currentUser;

    public SetDuesConcessionCommandHandler(
        DuesAccessService access,
        IUnitOfWork dues,
        IMembershipDirectory memberships,
        ICurrentUserContext currentUser)
    {
        _access = access;
        _dues = dues;
        _memberships = memberships;
        _currentUser = currentUser;
    }

    public async Task<ServiceResult<Unit>> Handle(SetDuesConcessionCommand request, CancellationToken cancellationToken)
    {
        var (group, failure) = await _access.OpenCashBoxAsync<Unit>(request.BoxKey, cancellationToken);
        if (group is null)
        {
            return failure!;
        }

        var membership = (await _memberships.GetInKurinAsync(group.KurinKey, cancellationToken))
            .FirstOrDefault(m => m.MembershipKey == request.MembershipKey);
        if (membership is null || membership.GroupKey != group.GroupKey || membership.LeftAtUtc.HasValue)
        {
            return ServiceResult<Unit>.Failure(ResultType.NotFound, DuesErrors.NotInGroup, "They are not a youth of this гурток.");
        }

        var from = new DuesQuarterModel(request.Request.FromQuarter.Year, request.Request.FromQuarter.Number).Index;
        var existing = (await _dues.DuesConcessions.GetForKurinAsync(group.KurinKey, cancellationToken))
            .FirstOrDefault(c => c.MembershipKey == request.MembershipKey && c.FromQuarter == from);

        if (existing is null)
        {
            _dues.DuesConcessions.Create(new DuesConcession
            {
                KurinKey = group.KurinKey,
                MembershipKey = request.MembershipKey,
                FromQuarter = from,
                IsConcession = request.Request.IsConcession,
                SetByUserKey = _currentUser.UserId
            }, cancellationToken);
        }
        else
        {
            existing.IsConcession = request.Request.IsConcession;
            existing.SetByUserKey = _currentUser.UserId;
            existing.UpdatedDate = DateTime.UtcNow;
            _dues.DuesConcessions.Update(existing, cancellationToken);
        }

        await _dues.SaveChangesAsync(cancellationToken);
        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

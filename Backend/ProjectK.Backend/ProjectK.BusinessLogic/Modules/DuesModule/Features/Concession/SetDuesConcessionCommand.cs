using FluentValidation;
using ProjectK.BusinessLogic.Modules.DuesModule.Services;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Dtos.DuesModule;
using ProjectK.Common.Entities.DuesModule;
using ProjectK.Common.Models.DuesModule;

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

internal sealed class SetDuesConcessionCommandHandler(
    DuesAccessService access,
    IUnitOfWork dues,
    IKurinModule memberships,
    ICurrentUserContext currentUser)
    : IRequestHandler<SetDuesConcessionCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(SetDuesConcessionCommand request, CancellationToken cancellationToken)
    {
        var (group, failure) = await access.OpenCashBoxAsync<Unit>(request.BoxKey, cancellationToken);
        if (group is null)
        {
            return failure!;
        }

        var membership = (await memberships.GetInKurinAsync(group.KurinKey, cancellationToken))
            .FirstOrDefault(m => m.MembershipKey == request.MembershipKey);
        if (membership is null || membership.GroupKey != group.GroupKey || membership.LeftAtUtc.HasValue)
        {
            return ServiceResult<Unit>.Failure(ResultType.NotFound, DuesErrors.NotInGroup, "They are not a youth of this гурток.");
        }

        var from = new DuesQuarterModel(request.Request.FromQuarter.Year, request.Request.FromQuarter.Number).Index;
        var existing = (await dues.DuesConcessions.GetForKurinAsync(group.KurinKey, cancellationToken))
            .FirstOrDefault(c => c.MembershipKey == request.MembershipKey && c.FromQuarter == from);

        if (existing is null)
        {
            dues.DuesConcessions.Create(new DuesConcession
            {
                KurinKey = group.KurinKey,
                MembershipKey = request.MembershipKey,
                FromQuarter = from,
                IsConcession = request.Request.IsConcession,
                SetByUserKey = currentUser.UserId
            }, cancellationToken);
        }
        else
        {
            existing.IsConcession = request.Request.IsConcession;
            existing.SetByUserKey = currentUser.UserId;
            existing.UpdatedDate = DateTime.UtcNow;
            dues.DuesConcessions.Update(existing, cancellationToken);
        }

        await dues.SaveChangesAsync(cancellationToken);
        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

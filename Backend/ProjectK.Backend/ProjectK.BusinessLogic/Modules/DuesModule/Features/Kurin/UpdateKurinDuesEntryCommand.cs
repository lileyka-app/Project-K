using FluentValidation;
using ProjectK.BusinessLogic.Modules.DuesModule.Rules;
using ProjectK.BusinessLogic.Modules.DuesModule.Services;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Dtos.DuesModule;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Features.Kurin;

public sealed record UpdateKurinDuesEntryCommand(Guid KurinKey, Guid EntryKey, UpsertDuesEntryRequest Request) : IRequest<ServiceResult<Unit>>;

internal sealed class UpdateKurinDuesEntryCommandValidator : AbstractValidator<UpdateKurinDuesEntryCommand>
{
    public UpdateKurinDuesEntryCommandValidator(TimeProvider time)
    {
        RuleFor(c => c.KurinKey).NotEmpty();
        RuleFor(c => c.EntryKey).NotEmpty();
        RuleFor(c => c.Request).NotNull().ChildRules(request => DuesEntryRules.Apply(request, time, DuesEntryRules.KurinKinds));
    }
}

internal sealed class UpdateKurinDuesEntryCommandHandler(
    DuesAccessService access,
    DuesEntryService writer,
    IUnitOfWork dues,
    ICurrentUserContext currentUser,
    TimeProvider time)
    : IRequestHandler<UpdateKurinDuesEntryCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(UpdateKurinDuesEntryCommand request, CancellationToken cancellationToken)
    {
        if (access.Refuse<Unit>(request.KurinKey) is { } refused)
        {
            return refused;
        }

        var entry = await access.OwnEntryAsync(request.KurinKey, request.EntryKey, cancellationToken);
        if (entry is null)
        {
            return DuesErrors.NoEntry<Unit>();
        }

        if (entry.IsVerified)
        {
            return DuesErrors.Locked<Unit>("Звʼязковий");
        }

        if (await writer.CheckForKurinAsync<Unit>(request.KurinKey, request.Request, cancellationToken) is { } problem)
        {
            return problem;
        }

        DuesEntryService.Apply(entry, request.Request);
        DuesEntryRules.Record(entry, DuesEntryRules.Updated, currentUser.UserId, time.GetUtcNow().UtcDateTime);
        await dues.SaveChangesAsync(cancellationToken);

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

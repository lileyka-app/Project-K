using FluentValidation;
using ProjectK.BusinessLogic.Modules.DuesModule.Rules;
using ProjectK.BusinessLogic.Modules.DuesModule.Services;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Dtos.DuesModule;
using ProjectK.Common.Entities.DuesModule;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Features.Kurin;

public sealed record CreateKurinDuesEntryCommand(Guid KurinKey, UpsertDuesEntryRequest Request) : IRequest<ServiceResult<Guid>>;

internal sealed class CreateKurinDuesEntryCommandValidator : AbstractValidator<CreateKurinDuesEntryCommand>
{
    public CreateKurinDuesEntryCommandValidator(TimeProvider time)
    {
        RuleFor(c => c.KurinKey).NotEmpty();
        RuleFor(c => c.Request).NotNull().ChildRules(request => DuesEntryRules.Apply(request, time, DuesEntryRules.KurinKinds));
    }
}

internal sealed class CreateKurinDuesEntryCommandHandler(
    DuesAccessService access,
    DuesEntryService writer,
    IUnitOfWork dues,
    ICurrentUserContext currentUser,
    TimeProvider time)
    : IRequestHandler<CreateKurinDuesEntryCommand, ServiceResult<Guid>>
{
    public async Task<ServiceResult<Guid>> Handle(CreateKurinDuesEntryCommand request, CancellationToken cancellationToken)
    {
        if (access.Refuse<Guid>(request.KurinKey) is { } refused)
        {
            return refused;
        }

        if (await writer.CheckForKurinAsync<Guid>(request.KurinKey, request.Request, cancellationToken) is { } problem)
        {
            return problem;
        }

        var now = time.GetUtcNow().UtcDateTime;
        var entry = new DuesEntry { KurinKey = request.KurinKey, GroupKey = null, CreatedByUserKey = currentUser.UserId, CreatedDate = now };
        DuesEntryService.Apply(entry, request.Request);
        DuesEntryRules.Record(entry, DuesEntryRules.Created, currentUser.UserId, now);

        dues.DuesEntries.Create(entry, cancellationToken);
        await dues.SaveChangesAsync(cancellationToken);

        return new ServiceResult<Guid>(ResultType.Created, entry.DuesEntryKey);
    }
}

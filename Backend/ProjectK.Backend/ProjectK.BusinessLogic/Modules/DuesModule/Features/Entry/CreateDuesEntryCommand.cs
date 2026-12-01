using FluentValidation;
using ProjectK.BusinessLogic.Modules.DuesModule.Rules;
using ProjectK.BusinessLogic.Modules.DuesModule.Services;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Dtos.DuesModule;
using ProjectK.Common.Entities.DuesModule;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Features.Entry;

/// <summary>Writes a new operation into a гурток's box. Returns its key.</summary>
public sealed record CreateDuesEntryCommand(Guid GroupKey, UpsertDuesEntryRequest Request) : IRequest<ServiceResult<Guid>>;

internal sealed class CreateDuesEntryCommandValidator : AbstractValidator<CreateDuesEntryCommand>
{
    public CreateDuesEntryCommandValidator(TimeProvider time)
    {
        RuleFor(c => c.GroupKey).NotEmpty();
        RuleFor(c => c.Request).NotNull().ChildRules(request => DuesEntryRules.Apply(request, time, DuesEntryRules.GroupKinds));
    }
}

internal sealed class CreateDuesEntryCommandHandler(
    DuesAccessService access,
    DuesEntryService writer,
    IUnitOfWork dues,
    ICurrentUserContext currentUser,
    TimeProvider time)
    : IRequestHandler<CreateDuesEntryCommand, ServiceResult<Guid>>
{
    public async Task<ServiceResult<Guid>> Handle(CreateDuesEntryCommand request, CancellationToken cancellationToken)
    {
        var (group, failure) = await access.OpenGroupAsync<Guid>(request.GroupKey, cancellationToken);
        if (group is null)
        {
            return failure!;
        }

        if (await writer.CheckForGroupAsync<Guid>(group, request.Request, cancellationToken) is { } problem)
        {
            return problem;
        }

        var now = time.GetUtcNow().UtcDateTime;
        var entry = new DuesEntry
        {
            KurinKey = group.KurinKey,
            GroupKey = group.GroupKey,
            CreatedByUserKey = currentUser.UserId,
            CreatedDate = now
        };
        DuesEntryService.Apply(entry, request.Request);
        DuesEntryRules.Record(entry, DuesEntryRules.Created, currentUser.UserId, now);

        dues.DuesEntries.Create(entry, cancellationToken);
        await dues.SaveChangesAsync(cancellationToken);

        return new ServiceResult<Guid>(ResultType.Created, entry.DuesEntryKey);
    }
}

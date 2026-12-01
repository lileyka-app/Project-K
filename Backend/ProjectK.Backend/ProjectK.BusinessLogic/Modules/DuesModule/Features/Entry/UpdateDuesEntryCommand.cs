using FluentValidation;
using ProjectK.BusinessLogic.Modules.DuesModule.Rules;
using ProjectK.BusinessLogic.Modules.DuesModule.Services;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Dtos.DuesModule;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Features.Entry;

/// <summary>Rewrites an operation that nobody has verified yet. A verified one is locked (409).</summary>
public sealed record UpdateDuesEntryCommand(Guid GroupKey, Guid EntryKey, UpsertDuesEntryRequest Request)
    : IRequest<ServiceResult<Unit>>;

internal sealed class UpdateDuesEntryCommandValidator : AbstractValidator<UpdateDuesEntryCommand>
{
    public UpdateDuesEntryCommandValidator(TimeProvider time)
    {
        RuleFor(c => c.GroupKey).NotEmpty();
        RuleFor(c => c.EntryKey).NotEmpty();
        RuleFor(c => c.Request).NotNull().ChildRules(request => DuesEntryRules.Apply(request, time, DuesEntryRules.GroupKinds));
    }
}

internal sealed class UpdateDuesEntryCommandHandler(
    DuesAccessService access,
    DuesEntryService writer,
    IUnitOfWork dues,
    ICurrentUserContext currentUser,
    TimeProvider time)
    : IRequestHandler<UpdateDuesEntryCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(UpdateDuesEntryCommand request, CancellationToken cancellationToken)
    {
        var (group, failure) = await access.OpenGroupAsync<Unit>(request.GroupKey, cancellationToken);
        if (group is null)
        {
            return failure!;
        }

        var entry = await dues.DuesEntries.GetByKeyAsync(request.EntryKey, cancellationToken);
        if (entry is null || entry.GroupKey != group.GroupKey || entry.IsDeleted)
        {
            return DuesErrors.NoEntry<Unit>();
        }

        if (DuesEntryRules.Check(entry) is { } locked)
        {
            return locked;
        }

        if (await writer.CheckForGroupAsync<Unit>(group, request.Request, cancellationToken) is { } problem)
        {
            return problem;
        }

        DuesEntryService.Apply(entry, request.Request);
        DuesEntryRules.Record(entry, DuesEntryRules.Updated, currentUser.UserId, time.GetUtcNow().UtcDateTime);
        await dues.SaveChangesAsync(cancellationToken);

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

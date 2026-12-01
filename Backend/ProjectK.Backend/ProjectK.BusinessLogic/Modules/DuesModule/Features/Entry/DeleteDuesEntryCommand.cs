using ProjectK.BusinessLogic.Modules.DuesModule.Rules;
using ProjectK.BusinessLogic.Modules.DuesModule.Services;
using ProjectK.Common.Contracts.DuesModule;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Features.Entry;

/// <summary>Marks an unverified operation deleted. The row and its trail stay.</summary>
public sealed record DeleteDuesEntryCommand(Guid GroupKey, Guid EntryKey) : IRequest<ServiceResult<Unit>>;

internal sealed class DeleteDuesEntryCommandHandler(
    DuesAccessService access,
    IUnitOfWork dues,
    ICurrentUserContext currentUser,
    TimeProvider time)
    : IRequestHandler<DeleteDuesEntryCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(DeleteDuesEntryCommand request, CancellationToken cancellationToken)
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

        var now = time.GetUtcNow().UtcDateTime;
        entry.DeletedAtUtc = now;
        entry.DeletedByUserKey = currentUser.UserId;
        DuesEntryRules.Record(entry, DuesEntryRules.Deleted, currentUser.UserId, now);
        await dues.SaveChangesAsync(cancellationToken);

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

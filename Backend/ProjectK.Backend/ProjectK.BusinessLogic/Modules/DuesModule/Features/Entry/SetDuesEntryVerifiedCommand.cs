using ProjectK.BusinessLogic.Modules.DuesModule.Rules;
using ProjectK.BusinessLogic.Modules.DuesModule.Services;
using ProjectK.Common.Contracts.DuesModule;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Features.Entry;

/// <summary>
/// The впорядник's mark: "I looked, it is right". Setting it locks the operation; taking it off
/// opens it again. Both leave a trail.
/// </summary>
public sealed record SetDuesEntryVerifiedCommand(Guid GroupKey, Guid EntryKey, bool IsVerified) : IRequest<ServiceResult<Unit>>;

internal sealed class SetDuesEntryVerifiedCommandHandler(
    DuesAccessService access,
    IUnitOfWork dues,
    ICurrentUserContext currentUser,
    TimeProvider time)
    : IRequestHandler<SetDuesEntryVerifiedCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(SetDuesEntryVerifiedCommand request, CancellationToken cancellationToken)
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

        if (entry.IsVerified == request.IsVerified)
        {
            return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
        }

        var now = time.GetUtcNow().UtcDateTime;
        entry.VerifiedAtUtc = request.IsVerified ? now : null;
        entry.VerifiedByUserKey = request.IsVerified ? currentUser.UserId : null;
        DuesEntryRules.Record(entry, request.IsVerified ? DuesEntryRules.Verified : DuesEntryRules.Unverified, currentUser.UserId, now);
        await dues.SaveChangesAsync(cancellationToken);

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}

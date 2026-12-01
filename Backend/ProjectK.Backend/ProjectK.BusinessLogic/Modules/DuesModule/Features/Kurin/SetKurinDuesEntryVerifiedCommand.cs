using ProjectK.BusinessLogic.Modules.DuesModule.Rules;
using ProjectK.BusinessLogic.Modules.DuesModule.Services;
using ProjectK.Common.Contracts.DuesModule;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Features.Kurin;

/// <summary>The Звʼязковий's mark on a kurin operation; setting it locks the operation.</summary>
public sealed record SetKurinDuesEntryVerifiedCommand(Guid KurinKey, Guid EntryKey, bool IsVerified) : IRequest<ServiceResult<Unit>>;

internal sealed class SetKurinDuesEntryVerifiedCommandHandler(
    DuesAccessService access,
    IUnitOfWork dues,
    ICurrentUserContext currentUser,
    TimeProvider time)
    : IRequestHandler<SetKurinDuesEntryVerifiedCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(SetKurinDuesEntryVerifiedCommand request, CancellationToken cancellationToken)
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

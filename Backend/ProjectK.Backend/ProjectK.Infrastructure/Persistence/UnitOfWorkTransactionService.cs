using Microsoft.EntityFrameworkCore.Storage;
using ProjectK.Common.Contracts.Shared;

namespace ProjectK.Infrastructure.Persistence;

/// <summary>
/// Adapts EF Core's transaction to <see cref="IUnitOfWorkTransaction"/>, so the provider type stays
/// inside Infrastructure.
/// </summary>
internal sealed class UnitOfWorkTransactionService(IDbContextTransaction transaction) : IUnitOfWorkTransaction
{
    public Task CommitAsync(CancellationToken cancellationToken = default)
        => transaction.CommitAsync(cancellationToken);

    public Task RollbackAsync(CancellationToken cancellationToken = default)
        => transaction.RollbackAsync(cancellationToken);

    public ValueTask DisposeAsync() => transaction.DisposeAsync();
}

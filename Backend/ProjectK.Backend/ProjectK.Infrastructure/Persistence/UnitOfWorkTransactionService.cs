using Microsoft.EntityFrameworkCore.Storage;
using ProjectK.Common.Contracts.Shared;

namespace ProjectK.Infrastructure.Persistence;

/// <summary>
/// Adapts EF Core's transaction to <see cref="IUnitOfWorkTransaction"/>, so the provider type stays
/// inside Infrastructure.
/// </summary>
internal sealed class UnitOfWorkTransactionService : IUnitOfWorkTransaction
{
    private readonly IDbContextTransaction _transaction;

    public UnitOfWorkTransactionService(IDbContextTransaction transaction)
    {
        _transaction = transaction;
    }

    public Task CommitAsync(CancellationToken cancellationToken = default)
        => _transaction.CommitAsync(cancellationToken);

    public Task RollbackAsync(CancellationToken cancellationToken = default)
        => _transaction.RollbackAsync(cancellationToken);

    public ValueTask DisposeAsync() => _transaction.DisposeAsync();
}

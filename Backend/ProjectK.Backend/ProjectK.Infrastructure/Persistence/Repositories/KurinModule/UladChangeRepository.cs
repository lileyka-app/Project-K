using Microsoft.EntityFrameworkCore;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Infrastructure.Persistence;

namespace ProjectK.Infrastructure.Persistence.Repositories.KurinModule;

public class UladChangeRepository : BaseEntityRepository<UladChange>, IUladChangeRepository
{
    public UladChangeRepository(AppDbContext context) : base(context)
    {
    }

    public Task<UladChange?> GetPendingForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => Context.UladChanges
            .FirstOrDefaultAsync(r => r.KurinKey == kurinKey && r.Status == UladChangeStatus.Pending, cancellationToken);

    public async Task<bool> TrySettleAsync(Guid requestKey, UladChangeStatus status, Guid? reviewedByUserKey, DateTime reviewedAtUtc, CancellationToken cancellationToken = default)
        => await Context.UladChanges
            .Where(r => r.UladChangeKey == requestKey && r.Status == UladChangeStatus.Pending)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(r => r.Status, status)
                    .SetProperty(r => r.ReviewedByUserKey, reviewedByUserKey)
                    .SetProperty(r => r.ReviewedAtUtc, reviewedAtUtc),
                cancellationToken) == 1;

    public async Task<IReadOnlyList<UladChange>> GetInboxAsync(int settledShown, CancellationToken cancellationToken = default)
    {
        var pending = await Context.UladChanges
            .AsNoTracking()
            .Where(r => r.Status == UladChangeStatus.Pending)
            .ToListAsync(cancellationToken);
        var settled = await Context.UladChanges
            .AsNoTracking()
            .Where(r => r.Status != UladChangeStatus.Pending)
            .OrderByDescending(r => r.RequestedAtUtc)
            .Take(settledShown)
            .ToListAsync(cancellationToken);

        return [.. pending.Concat(settled).OrderByDescending(r => r.RequestedAtUtc)];
    }
}

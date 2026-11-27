using Microsoft.EntityFrameworkCore;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Infrastructure.Persistence;

namespace ProjectK.Infrastructure.Persistence.Repositories.KurinModule;

public class MembershipTransferRepository : BaseEntityRepository<MembershipTransfer>, IMembershipTransferRepository
{
    public MembershipTransferRepository(AppDbContext context) : base(context)
    {
    }

    public Task<MembershipTransfer?> GetAsync(Guid membershipRequestKey, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(r => r.MembershipTransferKey == membershipRequestKey, cancellationToken);

    public async Task<IReadOnlyList<MembershipTransfer>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(r => r.FromKurinKey == kurinKey || r.ToKurinKey == kurinKey)
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<MembershipTransfer>> GetPendingAsync(Guid memberKey, Guid toKurinKey, CancellationToken cancellationToken = default)
        => await Set
            .Where(r => r.MemberKey == memberKey && r.ToKurinKey == toKurinKey && r.Status == MembershipTransferStatus.Pending)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<MembershipTransfer>> GetOpenForMemberAsync(Guid memberKey, DateTime nowUtc, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(r => r.MemberKey == memberKey && r.FromKurinKey == null && r.Status == MembershipTransferStatus.Pending && r.ExpiresAtUtc > nowUtc)
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(cancellationToken);

    public Task<int> CountOpenToAnswerAsync(Guid fromKurinKey, DateTime nowUtc, CancellationToken cancellationToken = default)
        => Set.CountAsync(
            r => r.FromKurinKey == fromKurinKey && r.Status == MembershipTransferStatus.Pending && r.ExpiresAtUtc > nowUtc,
            cancellationToken);

    public async Task<IReadOnlyList<MembershipTransfer>> GetPendingFromAsync(Guid memberKey, Guid fromKurinKey, CancellationToken cancellationToken = default)
        => await Set
            .Where(r => r.MemberKey == memberKey && r.FromKurinKey == fromKurinKey && r.Status == MembershipTransferStatus.Pending)
            .ToListAsync(cancellationToken);
}

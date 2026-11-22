using Microsoft.EntityFrameworkCore;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Infrastructure.Persistence;

namespace ProjectK.Infrastructure.Persistence.Repositories.IdentityModule;

public class UserTileLayoutRepository : BaseEntityRepository<UserTileLayout>, IUserTileLayoutRepository
{

    public UserTileLayoutRepository(AppDbContext context) : base(context)
    {
    }

    public override async Task<bool> ExistsAsync(Guid entityKey, CancellationToken cancellationToken = default)
    {
        return await Context.UserTileLayouts
            .AnyAsync(x => x.UserTileLayoutKey == entityKey, cancellationToken);
    }

    public override async Task<UserTileLayout?> GetByKeyAsync(Guid entityKey, CancellationToken cancellationToken = default)
    {
        return await Context.UserTileLayouts
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserTileLayoutKey == entityKey, cancellationToken);
    }

    public async Task<IEnumerable<UserTileLayout>> GetByUserAsync(Guid userKey, CancellationToken cancellationToken = default)
    {
        return await Context.UserTileLayouts
            .AsNoTracking()
            .Where(x => x.UserKey == userKey)
            .ToListAsync(cancellationToken);
    }

    public async Task<UserTileLayout?> GetByBoardAsync(Guid userKey, string boardKey, CancellationToken cancellationToken = default)
    {
        return await Context.UserTileLayouts
            .FirstOrDefaultAsync(x => x.UserKey == userKey && x.BoardKey == boardKey, cancellationToken);
    }

}

using Microsoft.EntityFrameworkCore;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Entities.DuesModule;
using ProjectK.Infrastructure.Persistence;

namespace ProjectK.Infrastructure.Persistence.Repositories.DuesModule;

public class KurinDuesSettingsRepository : BaseEntityRepository<KurinDuesSettings>, IKurinDuesSettingsRepository
{
    public KurinDuesSettingsRepository(AppDbContext context) : base(context)
    {
    }

    public Task<KurinDuesSettings?> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(e => e.KurinKey == kurinKey, cancellationToken);
}

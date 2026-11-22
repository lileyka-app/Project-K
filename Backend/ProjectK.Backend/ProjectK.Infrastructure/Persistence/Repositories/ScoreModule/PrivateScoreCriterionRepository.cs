using Microsoft.EntityFrameworkCore;
using ProjectK.Common.Contracts.ScoreModule;
using ProjectK.Common.Entities.ScoreModule;
using ProjectK.Infrastructure.Persistence;

namespace ProjectK.Infrastructure.Persistence.Repositories.ScoreModule;

public class PrivateScoreCriterionRepository : BaseEntityRepository<PrivateScoreCriterion>, IPrivateScoreCriterionRepository
{
    public PrivateScoreCriterionRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<PrivateScoreCriterion>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(e => e.KurinKey == kurinKey)
            .OrderBy(e => e.Name)
            .ToListAsync(cancellationToken);
}

using Microsoft.EntityFrameworkCore;
using ProjectK.Common.Contracts.ScoreModule;
using ProjectK.Common.Entities.ScoreModule;
using ProjectK.Infrastructure.Persistence;

namespace ProjectK.Infrastructure.Persistence.Repositories.ScoreModule;

public class ScoreNotHeldOccurrenceRepository : BaseEntityRepository<ScoreNotHeldOccurrence>, IScoreNotHeldOccurrenceRepository
{
    public ScoreNotHeldOccurrenceRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<ScoreNotHeldOccurrence>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(e => e.KurinKey == kurinKey)
            .ToListAsync(cancellationToken);

    public Task<ScoreNotHeldOccurrence?> FindAsync(Guid agendaItemKey, DateTime occurrenceStartUtc, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(e => e.AgendaItemKey == agendaItemKey && e.OccurrenceStartUtc == occurrenceStartUtc, cancellationToken);
}

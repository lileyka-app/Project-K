using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Entities.KraiModule;

namespace ProjectK.Infrastructure.Persistence.Repositories.KraiModule;

public class KraiRepository(AppDbContext context) : IKraiRepository
{
    public async Task<IReadOnlyList<Krai>> GetAllAsync(CancellationToken token = default)
    {
        return await context.Krais.AsNoTracking().OrderBy(k => k.Code).ToListAsync(token);
    }

    public Task<bool> ExistsAsync(string code, CancellationToken token = default)
    {
        return context.Krais.AnyAsync(k => k.Code == code, token);
    }

    public Task<Krai?> GetAsync(string code, CancellationToken token = default)
    {
        return context.Krais.AsNoTracking().FirstOrDefaultAsync(k => k.Code == code, token);
    }

    public Task<Krai?> GetForUpdateAsync(string code, CancellationToken token = default)
    {
        return context.Krais.FirstOrDefaultAsync(k => k.Code == code, token);
    }

    public void Add(Krai krai)
    {
        context.Krais.Add(krai);
    }

    public Task<KraiProfileRevision?> GetLatestProfileRevisionAsync(string code, CancellationToken token = default)
    {
        return context.KraiProfileRevisions
            .AsNoTracking()
            .Where(r => r.KraiCode == code)
            .OrderByDescending(r => r.Revision)
            .FirstOrDefaultAsync(token);
    }

    public Task<KraiProfileRevision?> GetProfileRevisionAsync(string code, int revision, CancellationToken token = default)
    {
        return context.KraiProfileRevisions
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.KraiCode == code && r.Revision == revision, token);
    }

    public async Task<IReadOnlyList<KraiProfileRevision>> GetProfileRevisionsAsync(string code, CancellationToken token = default)
    {
        return await context.KraiProfileRevisions
            .AsNoTracking()
            .Where(r => r.KraiCode == code)
            .OrderByDescending(r => r.Revision)
            .ToListAsync(token);
    }

    public void AddProfileRevision(KraiProfileRevision revision)
    {
        context.KraiProfileRevisions.Add(revision);
    }
}

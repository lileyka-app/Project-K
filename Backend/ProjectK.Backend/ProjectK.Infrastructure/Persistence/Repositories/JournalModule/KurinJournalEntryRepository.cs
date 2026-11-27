using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Entities.JournalModule;
using ProjectK.Infrastructure.Persistence;

namespace ProjectK.Infrastructure.Persistence.Repositories.JournalModule;

/// <summary>
/// Tracks an entry on the request's <see cref="AppDbContext"/> — the same instance every unit of
/// work of the request saves through — and leaves the saving to the handler.
/// </summary>
public sealed class KurinJournalEntryRepository : IKurinJournalEntryRepository
{
    private readonly AppDbContext _context;

    public KurinJournalEntryRepository(AppDbContext context)
    {
        _context = context;
    }

    public void Add(KurinJournalEntry entry) => _context.KurinJournalEntries.Add(entry);
}

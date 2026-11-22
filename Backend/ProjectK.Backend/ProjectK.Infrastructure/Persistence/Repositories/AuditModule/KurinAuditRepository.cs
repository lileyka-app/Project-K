using ProjectK.Common.Contracts.AuditModule;
using ProjectK.Common.Entities.AuditModule;
using ProjectK.Infrastructure.Persistence;

namespace ProjectK.Infrastructure.Persistence.Repositories.AuditModule;

/// <summary>
/// Tracks an entry on the request's <see cref="AppDbContext"/> — the same instance every unit of
/// work of the request saves through — and leaves the saving to the handler.
/// </summary>
public sealed class KurinAuditRepository : IKurinAuditRepository
{
    private readonly AppDbContext _context;

    public KurinAuditRepository(AppDbContext context)
    {
        _context = context;
    }

    public void Add(KurinAuditEvent entry) => _context.KurinAuditEvents.Add(entry);
}

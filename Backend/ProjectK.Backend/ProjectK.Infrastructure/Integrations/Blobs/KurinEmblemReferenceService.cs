using Microsoft.EntityFrameworkCore;
using ProjectK.Infrastructure.Persistence;

namespace ProjectK.Infrastructure.Integrations.Blobs;

/// <summary>The emblems senior kurins point at, so the orphan cleanup leaves them and sweeps the replaced ones.</summary>
public sealed class KurinEmblemReferenceService : IPhotoReferenceService
{
    private readonly AppDbContext _db;

    public KurinEmblemReferenceService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyCollection<string>> GetAllReferencedBlobNamesAsync(CancellationToken cancellationToken)
        => await _db.Kurins
            .AsNoTracking()
            .IgnoreAutoIncludes()
            .Where(k => k.EmblemBlobName != null && k.EmblemBlobName != "")
            .Select(k => k.EmblemBlobName!)
            .Distinct()
            .ToListAsync(cancellationToken);
}

namespace ProjectK.Infrastructure.Integrations.Blobs;

/// <summary>The emblems senior kurins point at, so the orphan cleanup leaves them and sweeps the replaced ones.</summary>
public sealed class KurinEmblemReferenceService(AppDbContext db) : IPhotoReferenceService
{
    public async Task<IReadOnlyCollection<string>> GetAllReferencedBlobNamesAsync(CancellationToken cancellationToken)
        => await db.Kurins
            .AsNoTracking()
            .IgnoreAutoIncludes()
            .Where(k => k.EmblemBlobName != null && k.EmblemBlobName != "")
            .Select(k => k.EmblemBlobName!)
            .Distinct()
            .ToListAsync(cancellationToken);
}

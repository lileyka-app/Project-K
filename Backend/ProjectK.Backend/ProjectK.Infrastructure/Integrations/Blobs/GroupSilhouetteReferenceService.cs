namespace ProjectK.Infrastructure.Integrations.Blobs;

public sealed class GroupSilhouetteReferenceService(AppDbContext db) : IPhotoReferenceService
{
    public async Task<IReadOnlyCollection<string>> GetAllReferencedBlobNamesAsync(CancellationToken cancellationToken)
    {
        var silhouetteBlobNames = await db.Groups
            .AsNoTracking()
            .Where(g => g.SilhouetteBlobName != null && g.SilhouetteBlobName != "")
            .Select(g => g.SilhouetteBlobName!)
            .ToListAsync(cancellationToken);

        return silhouetteBlobNames
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }
}

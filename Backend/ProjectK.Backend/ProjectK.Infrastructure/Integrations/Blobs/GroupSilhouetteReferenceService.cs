using Microsoft.EntityFrameworkCore;
using ProjectK.Infrastructure.Persistence;

namespace ProjectK.Infrastructure.Integrations.Blobs;

public sealed class GroupSilhouetteReferenceService : IPhotoReferenceService
{
    private readonly AppDbContext _db;

    public GroupSilhouetteReferenceService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyCollection<string>> GetAllReferencedBlobNamesAsync(CancellationToken cancellationToken)
    {
        var silhouetteBlobNames = await _db.Groups
            .AsNoTracking()
            .Where(g => g.SilhouetteBlobName != null && g.SilhouetteBlobName != "")
            .Select(g => g.SilhouetteBlobName!)
            .ToListAsync(cancellationToken);

        return silhouetteBlobNames
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }
}

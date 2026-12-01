namespace ProjectK.Infrastructure.Integrations.Blobs;

public class MemberPhotoReferenceService(AppDbContext db) : IPhotoReferenceService
{
    public async Task<IReadOnlyCollection<string>> GetAllReferencedBlobNamesAsync(CancellationToken cancellationToken)
    {
        var memberPhotoBlobNames = await db.Members
            .AsNoTracking()
            .Where(m => m.ProfilePhotoBlobName != null && m.ProfilePhotoBlobName != "")
            .Select(m => m.ProfilePhotoBlobName!)
            .ToListAsync(cancellationToken);

        return memberPhotoBlobNames
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }
}

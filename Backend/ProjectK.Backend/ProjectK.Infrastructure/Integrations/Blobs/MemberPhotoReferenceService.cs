using Microsoft.EntityFrameworkCore;
using ProjectK.Infrastructure.Persistence;

namespace ProjectK.Infrastructure.Integrations.Blobs;

public class MemberPhotoReferenceService : IPhotoReferenceService
{
    private readonly AppDbContext _db;
    public MemberPhotoReferenceService(AppDbContext db) => _db = db;

    public async Task<IReadOnlyCollection<string>> GetAllReferencedBlobNamesAsync(CancellationToken cancellationToken)
    {
        var memberPhotoBlobNames = await _db.Members
            .AsNoTracking()
            .Where(m => m.ProfilePhotoBlobName != null && m.ProfilePhotoBlobName != "")
            .Select(m => m.ProfilePhotoBlobName!)
            .ToListAsync(cancellationToken);

        return memberPhotoBlobNames
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }
}

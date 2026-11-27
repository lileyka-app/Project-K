using ProjectK.Infrastructure.Persistence;
using ProjectK.Infrastructure.Persistence.Repositories.ProbesAndBadgesModule;

namespace ProjectK.Infrastructure.Integrations.Blobs;

/// <summary>
/// The files of the third probe: pictures of projects and the camp посвідка. A picture removed from
/// a text loses its row on save, a replaced посвідка its column, and a removed project or person
/// takes theirs along; what is left without a reference is swept.
/// </summary>
public sealed class ProbeProjectImageReferenceService : IPhotoReferenceService
{
    private readonly AppDbContext _db;

    public ProbeProjectImageReferenceService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyCollection<string>> GetAllReferencedBlobNamesAsync(CancellationToken cancellationToken)
    {
        var names = await new ProbeProjectRepository(_db).GetAllImageBlobNamesAsync(cancellationToken);
        return names.Distinct(StringComparer.Ordinal).ToList();
    }
}

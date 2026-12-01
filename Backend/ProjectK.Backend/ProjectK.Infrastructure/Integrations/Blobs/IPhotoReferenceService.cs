namespace ProjectK.Infrastructure.Integrations.Blobs;

public interface IPhotoReferenceService
{
    Task<IReadOnlyCollection<string>> GetAllReferencedBlobNamesAsync(CancellationToken cancellationToken);
}

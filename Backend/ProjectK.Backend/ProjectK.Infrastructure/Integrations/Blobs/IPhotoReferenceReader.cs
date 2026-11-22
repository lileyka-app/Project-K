namespace ProjectK.Infrastructure.Integrations.Blobs;

public interface IPhotoReferenceReader
{
    Task<IReadOnlyCollection<string>> GetAllReferencedBlobNamesAsync(CancellationToken cancellationToken);
}

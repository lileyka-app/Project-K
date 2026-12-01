namespace ProjectK.Infrastructure.Integrations.Blobs;

public sealed class CompositePhotoReferenceService : IPhotoReferenceService
{
    private readonly IReadOnlyCollection<IPhotoReferenceService> _providers;

    public CompositePhotoReferenceService(IEnumerable<IPhotoReferenceService> providers)
    {
        _providers = providers.ToList();
    }

    public async Task<IReadOnlyCollection<string>> GetAllReferencedBlobNamesAsync(CancellationToken cancellationToken)
    {
        var references = new HashSet<string>(StringComparer.Ordinal);

        foreach (var provider in _providers)
        {
            var providerReferences = await provider.GetAllReferencedBlobNamesAsync(cancellationToken)
                .ConfigureAwait(false);

            references.UnionWith(providerReferences.Where(blobName => !string.IsNullOrWhiteSpace(blobName)));
        }

        return references.ToList();
    }
}

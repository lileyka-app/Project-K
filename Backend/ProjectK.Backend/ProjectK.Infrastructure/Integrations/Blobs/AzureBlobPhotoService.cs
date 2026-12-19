using System.Collections.Concurrent;
using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Options.Shared;

namespace ProjectK.Infrastructure.Integrations.Blobs;

public sealed partial class AzureBlobPhotoService : IPhotoService, IDisposable
{
    private readonly BlobContainerClient _container;
    private readonly BlobStorageOptions _options;
    private volatile bool _containerInitialized;
    private readonly SemaphoreSlim _containerInitLock = new(1, 1);
    private readonly IBlobReadLinkService _links;
    private readonly ILogger _logger;
    private readonly PhotoEncodingService _encoding;

    private readonly ConcurrentDictionary<string, bool> _usageCache = new();

    public AzureBlobPhotoService(
        BlobStorageOptions options,
        IBlobReadLinkService links,
        ILogger<AzureBlobPhotoService>? logger = null)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        if (string.IsNullOrWhiteSpace(_options.ConnectionString))
        {
            throw new ArgumentException("Blob storage connection string is not configured.");
        }
        var blobServiceClient = new BlobServiceClient(_options.ConnectionString);
        _container = blobServiceClient.GetBlobContainerClient(_options.ContainerName);
        _links = links;
        _logger = logger ?? NullLogger<AzureBlobPhotoService>.Instance;
        _encoding = new PhotoEncodingService(logger);
    }

    public async Task<PhotoUploadModel> UploadPhotoAsync(Stream photoStream, string fileName, CancellationToken cancellationToken)
        => await UploadPhotoAsync(photoStream, fileName, BlobUploadContextModel.MemberPhoto, cancellationToken).ConfigureAwait(false);

    public async Task<PhotoUploadModel> UploadPhotoAsync(
        Stream photoStream,
        string fileName,
        BlobUploadContextModel uploadContext,
        CancellationToken cancellationToken)
    {
        if (photoStream is null)
            throw new ArgumentException("Порожній вміст файлу.", nameof(photoStream));
        if (string.IsNullOrWhiteSpace(fileName))
            throw new ArgumentException("Порожня назва файлу.", nameof(fileName));
        ArgumentNullException.ThrowIfNull(uploadContext);

        await EnsureContainerAsync(cancellationToken).ConfigureAwait(false);

        var upload = await _encoding.PrepareUploadAsync(photoStream, fileName, uploadContext, cancellationToken).ConfigureAwait(false);

        var blobName = BuildBlobName(uploadContext, upload.FinalExtension);
        var blobClient = _container.GetBlobClient(blobName);

        var headers = new BlobHttpHeaders
        {
            ContentType = upload.ContentType,
            CacheControl = "public, max-age=31536000",
            // A PDF is let in by its signature alone, so the browser downloads it instead of
            // rendering it from the storage domain.
            ContentDisposition = uploadContext.ProcessingMode == BlobUploadProcessingMode.KeepPdf ? "attachment; filename=\"posvidka.pdf\"" : null
        };

        await using var ms = new MemoryStream(upload.ProcessedBytes);
        await blobClient.UploadAsync(ms, new BlobUploadOptions { HttpHeaders = headers }, cancellationToken)
            .ConfigureAwait(false);

        var url = uploadContext == BlobUploadContextModel.FeedbackScreenshot
            ? _links.ForSharing(blobName)!
            : _links.For(blobName)!;
        return new PhotoUploadModel(blobName, url, upload.ProcessedBytes.LongLength);
    }

    // byte[] overloads buffer into a MemoryStream and reuse the stream-based path,
    // so existing byte[] callers keep working while the hot path avoids the extra copy.
    public async Task<PhotoUploadModel> UploadPhotoAsync(byte[] photoBytes, string fileName, CancellationToken cancellationToken)
        => await UploadPhotoAsync(photoBytes, fileName, BlobUploadContextModel.MemberPhoto, cancellationToken).ConfigureAwait(false);

    public async Task<PhotoUploadModel> UploadPhotoAsync(
        byte[] photoBytes,
        string fileName,
        BlobUploadContextModel uploadContext,
        CancellationToken cancellationToken)
    {
        if (photoBytes is null || photoBytes.Length == 0)
            throw new ArgumentException("Порожній вміст файлу.", nameof(photoBytes));

        await using var ms = new MemoryStream(photoBytes, writable: false);
        return await UploadPhotoAsync(ms, fileName, uploadContext, cancellationToken).ConfigureAwait(false);
    }

    public async Task<bool> DeletePhotoAsync(string photoUrl, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(photoUrl))
            return false;

        string blobName;
        if (photoUrl.Contains("://"))
        {
            if (!TryExtractBlobName(photoUrl, out blobName))
                return false;
        }
        else
        {
            blobName = photoUrl;
        }

        await EnsureContainerAsync(cancellationToken).ConfigureAwait(false);
        var blobClient = _container.GetBlobClient(blobName);
        try
        {
            var resp = await blobClient.DeleteIfExistsAsync(DeleteSnapshotsOption.IncludeSnapshots, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
            return resp.Value;
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return false;
        }
    }

    // Helper that could be invoked externally (not part of interface) to mark a blob as in-use again.
    public async Task MarkInUseAsync(string photoUrl, bool inUse, CancellationToken cancellationToken)
    {
        if (!TryExtractBlobName(photoUrl, out var blobName))
            return;

        await EnsureContainerAsync(cancellationToken).ConfigureAwait(false);

        var blobClient = _container.GetBlobClient(blobName);
        try
        {
            var props = await blobClient.GetPropertiesAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
            var metadata = props.Value.Metadata ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            metadata[_options.UsageMetadataKey] = inUse ? "true" : "false";
            await blobClient.SetMetadataAsync(metadata, cancellationToken: cancellationToken).ConfigureAwait(false);
            _usageCache[blobName] = inUse;
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            // Ignore missing blob.
        }
    }

    public Task PrepareStorageAsync(CancellationToken cancellationToken) => EnsureContainerAsync(cancellationToken);

    private async Task EnsureContainerAsync(CancellationToken cancellationToken)
    {
        if (_containerInitialized)
            return;

        await _containerInitLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_containerInitialized)
                return;

            // Private on purpose: photos of children are read only through signed links.
            if (_options.AutoCreateContainer)
            {
                await _container.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: cancellationToken)
                    .ConfigureAwait(false);
            }

            await ClosePublicAccessAsync(cancellationToken).ConfigureAwait(false);

            _containerInitialized = true;
        }
        finally
        {
            _containerInitLock.Release();
        }
    }

    // Containers made before links were signed allowed anonymous reads. Setting the policy also drops
    // stored access policies; none are used, every link is signed with the account key.
    private async Task ClosePublicAccessAsync(CancellationToken cancellationToken)
    {
        BlobContainerProperties properties;
        try
        {
            properties = (await _container.GetPropertiesAsync(cancellationToken: cancellationToken).ConfigureAwait(false)).Value;
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return;
        }

        if (properties.PublicAccess is null or PublicAccessType.None)
            return;

        await _container.SetAccessPolicyAsync(PublicAccessType.None, cancellationToken: cancellationToken).ConfigureAwait(false);
        LogClosedPublicAccessOnBlobContainer(_logger, _container.Name);
    }

    internal static string BuildBlobName(BlobUploadContextModel uploadContext, string extension)
        => BuildBlobName(uploadContext, extension, DateTime.UtcNow);

    internal static string BuildBlobName(BlobUploadContextModel uploadContext, string extension, DateTime utcNow)
    {
        var folder = NormalizeFolder(uploadContext.Folder);
        var datePath = $"{utcNow:yyyy'/'MM'/'dd}";
        var prefix = $"{folder}/{datePath}";
        return $"{prefix}/{Guid.NewGuid():N}{extension}";
    }

    // Select blobName from full URL (container/name...). Azure/Azurite
    private static bool TryExtractBlobName(string photoUrl, out string blobName)
    {
        blobName = string.Empty;
        if (!Uri.TryCreate(photoUrl, UriKind.Absolute, out var uri))
            return false;

        // /<container>/<blobName>
        var parts = uri.AbsolutePath.Trim('/').Split('/', 2, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2) return false;

        blobName = parts[1];
        return true;
    }

    private static string NormalizeFolder(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder))
            throw new ArgumentException("Blob upload folder is required.", nameof(folder));

        var normalized = folder.Trim().Trim('/');
        if (normalized.Length == 0 || normalized.Contains('\\') || normalized.Contains("..", StringComparison.Ordinal))
            throw new ArgumentException("Blob upload folder is invalid.", nameof(folder));

        return normalized;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Closed public access on blob container {Container}; photos are now read through signed links.")]
    private static partial void LogClosedPublicAccessOnBlobContainer(ILogger logger, string container);

    public void Dispose() => _containerInitLock.Dispose();
}

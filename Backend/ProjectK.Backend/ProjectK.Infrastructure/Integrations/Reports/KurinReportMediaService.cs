using Azure;
using Azure.Storage.Blobs;
using Microsoft.Extensions.Logging;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Options.Shared;

namespace ProjectK.Infrastructure.Integrations.Reports;

public sealed partial class KurinReportMediaService : IKurinReportMediaService
{
    private const long MaxReportImageBytes = 5 * 1024 * 1024;

    private readonly BlobStorageOptions _options;
    private readonly ILogger<KurinReportMediaService> _logger;
    private readonly Lazy<BlobContainerClient> _container;

    public KurinReportMediaService(
        BlobStorageOptions options,
        ILogger<KurinReportMediaService> logger)
    {
        _options = options;
        _logger = logger;
        _container = new Lazy<BlobContainerClient>(() =>
        {
            var client = new BlobServiceClient(_options.ConnectionString);
            return client.GetBlobContainerClient(_options.ContainerName);
        });
    }

    public async Task<byte[]?> TryDownloadAsync(string? blobName, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(blobName))
        {
            return null;
        }

        try
        {
            var blob = _container.Value.GetBlobClient(blobName);
            var properties = await blob.GetPropertiesAsync(cancellationToken: cancellationToken);

            if (properties.Value.ContentLength > MaxReportImageBytes)
            {
                LogSkippingReportImage(_logger, blobName, properties.Value.ContentLength, MaxReportImageBytes);
                return null;
            }

            var response = await blob.DownloadContentAsync(cancellationToken);
            return response.Value.Content.ToArray();
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            LogSkippingMissingReportImageBlob(_logger, blobName);
            return null;
        }
        catch (Exception ex) when (ex is RequestFailedException or InvalidOperationException)
        {
            LogFailedToLoadReportImageBlob(_logger, ex, blobName);
            return null;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Skipping report image {BlobName}: content length {ContentLength} exceeds {MaxReportImageBytes}")]
    private static partial void LogSkippingReportImage(ILogger logger, string blobName, long contentLength, long maxReportImageBytes);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Skipping missing report image blob {BlobName}")]
    private static partial void LogSkippingMissingReportImageBlob(ILogger logger, string blobName);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Failed to load report image blob {BlobName}")]
    private static partial void LogFailedToLoadReportImageBlob(ILogger logger, Exception exception, string blobName);
}

using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Models.ProbesAndBadgesModule;

namespace ProjectK.Infrastructure.Integrations.Catalog;

/// <summary>
/// Відзначення pictures, fetched from the catalogue once and kept. Their URLs carry a content hash,
/// so a URL never changes what it points at and the cache needs no expiry.
/// </summary>
internal sealed partial class AwardImagesCatalogService(
    CatalogService store,
    IHttpClientFactory httpClients,
    ILogger<AwardImagesCatalogService> logger)
    : IAwardImagesCatalogService
{
    private readonly ConcurrentDictionary<string, CatalogImageModel> _cache = new();

    public async Task<CatalogImageModel?> GetAwardImageAsync(int level, bool colored, CancellationToken cancellationToken = default)
    {
        if (!store.State.AwardImages.TryGetValue(level, out var images))
        {
            return null;
        }

        var url = colored ? images.Color : images.Bw;
        if (string.IsNullOrEmpty(url))
        {
            return null;
        }

        if (_cache.TryGetValue(url, out var cached))
        {
            return cached;
        }

        try
        {
            using var response = await httpClients.CreateClient(CatalogDownloadService.HttpClientName).GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();
            var image = new CatalogImageModel(
                await response.Content.ReadAsByteArrayAsync(cancellationToken),
                response.Content.Headers.ContentType?.MediaType ?? "image/png");
            return _cache.GetOrAdd(url, image);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            LogCouldNotFetchTheAwardImage(logger, ex, url);
            return null;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not fetch the award image {Url}.")]
    private static partial void LogCouldNotFetchTheAwardImage(ILogger logger, Exception exception, string url);
}

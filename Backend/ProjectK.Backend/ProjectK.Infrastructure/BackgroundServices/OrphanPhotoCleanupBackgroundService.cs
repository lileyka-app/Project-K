using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProjectK.Common.Options.Shared;
using ProjectK.Common.Rules.Shared;
using ProjectK.Infrastructure.Integrations.Blobs;

namespace ProjectK.Infrastructure.BackgroundServices;

// Background service for cleaning up orphaned blob files (photos).
// Periodically compares the list of blobs with the set of references in the database.
public sealed partial class OrphanPhotoCleanupBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OrphanPhotoCleanupBackgroundService> _logger;
    private readonly BlobStorageOptions _blobOptions;
    private readonly OrphanCleanupOptions _options;
    private readonly SemaphoreSlim _runLock = new(1, 1);
    private readonly Random _rnd = new();

    public OrphanPhotoCleanupBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<OrphanPhotoCleanupBackgroundService> logger,
        BlobStorageOptions blobOptions,
        IOptions<OrphanCleanupOptions> cleanupOptions)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _blobOptions = blobOptions;
        _options = cleanupOptions.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            LogOrphanPhotoCleanupBackgroundServiceDisabled(_logger);
            return;
        }

        LogOrphanPhotoCleanupBackgroundServiceStarted(_logger, _options.Interval, _options.GracePeriod, _options.MaxDeletesPerRun);

        // Initial small jitter to avoid mass start after deployment
        // (could be removed if not needed)
        await Task.Delay(TimeSpan.FromSeconds(_rnd.Next(0, _options.JitterSeconds + 1)), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunOnceAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // ignore - shutting down
            }
            catch (Exception ex)
            {
                LogErrorWhileExecutingOrphanPhotoCleanup(_logger, ex);
            }

            var jitter = TimeSpan.FromSeconds(_rnd.Next(0, _options.JitterSeconds + 1));
            var delay = _options.Interval + jitter;

            try
            {
                await Task.Delay(delay, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        LogOrphanPhotoCleanupBackgroundServiceStopped(_logger);
    }

    private async Task RunOnceAsync(CancellationToken ct)
    {
        if (!await _runLock.WaitAsync(0, ct))
        {
            LogPreviousCleanupCycleStillRunning(_logger);
            return;
        }

        try
        {
            var start = DateTime.UtcNow;
            LogStartingOrphanPhotoCheck(_logger);

            using var scope = _scopeFactory.CreateScope();
            var referenceProvider = scope.ServiceProvider.GetRequiredService<IPhotoReferenceService>();

            var referencedBlobNames = await GetReferencedBlobNamesAsync(referenceProvider, ct);
            var container = await GetBlobContainerAsync(ct);

            if (container != null)
            {
                var allBlobs = await GetAllBlobsAsync(container, ct);
                var orphans = GetOrphanBlobs(allBlobs, referencedBlobNames);

                await ProcessOrphanBlobsAsync(container, orphans, ct);
            }

            var elapsed = DateTime.UtcNow - start;
            LogCleanupFinished(_logger, elapsed.TotalSeconds);
        }
        finally
        {
            _runLock.Release();
        }
    }

    private static async Task<HashSet<string>> GetReferencedBlobNamesAsync(IPhotoReferenceService referenceProvider, CancellationToken ct)
    {
        var referencedBlobNames = await referenceProvider.GetAllReferencedBlobNamesAsync(ct)
            .ConfigureAwait(false);

        return new HashSet<string>(referencedBlobNames, StringComparer.Ordinal);
    }

    private async Task<BlobContainerClient?> GetBlobContainerAsync(CancellationToken ct)
    {
        var blobService = new BlobServiceClient(_blobOptions.ConnectionString);
        var container = blobService.GetBlobContainerClient(_blobOptions.ContainerName);

        if (!await container.ExistsAsync(ct))
        {
            LogContainerDoesNotExist(_logger, _blobOptions.ContainerName);
            return null;
        }

        return container;
    }

    private static async Task<List<BlobItem>> GetAllBlobsAsync(BlobContainerClient container, CancellationToken ct)
    {
        var allBlobs = new List<BlobItem>();

        foreach (var prefix in GetCleanupPrefixes())
        {
            await foreach (var pageBlob in container.GetBlobsAsync(
                                traits: BlobTraits.None,
                                states: BlobStates.None,
                                prefix: prefix,
                                cancellationToken: ct))
            {
                allBlobs.Add(pageBlob);
            }
        }

        return allBlobs
            .DistinctBy(blob => blob.Name)
            .ToList();
    }

    private List<string> GetOrphanBlobs(List<BlobItem> allBlobs, HashSet<string> referencedSet)
    {
        LogTotalBlobCountInContainerReferenced(_logger, allBlobs.Count, referencedSet.Count);

        var now = DateTimeOffset.UtcNow;
        var graceThreshold = now - _options.GracePeriod;

        var orphans = allBlobs
            .Where(b => !referencedSet.Contains(b.Name))
            .Where(b => IsOldEnoughForDeletion(b, graceThreshold))
            .Select(b => b.Name)
            .Take(_options.MaxDeletesPerRun)
            .ToList();

        return orphans;
    }

    private static bool IsOldEnoughForDeletion(BlobItem blob, DateTimeOffset graceThreshold)
    {
        // Check age (LastModified can be null - then we do not delete for safety)
        return blob.Properties.LastModified is { } lastModified && lastModified < graceThreshold;
    }

    private async Task ProcessOrphanBlobsAsync(BlobContainerClient container, List<string> orphans, CancellationToken ct)
    {
        if (orphans.Count == 0)
        {
            LogNoOrphanBlobsFoundForDeletion(_logger);
            return;
        }

        LogFoundOrphanBlobsForDeletion(_logger, orphans.Count, _options.MaxDeletesPerRun, _options.DryRun);

        if (_options.DryRun)
        {
            LogDryRunResults(orphans);
            return;
        }

        var deleted = await DeleteOrphanBlobsAsync(container, orphans, ct);

        LogDeletedOfCandidates(_logger, deleted, orphans.Count);
    }

    private void LogDryRunResults(List<string> orphans)
    {
        foreach (var name in orphans)
            LogDryRunOrphan(_logger, name);
    }

    private async Task<int> DeleteOrphanBlobsAsync(BlobContainerClient container, List<string> orphans, CancellationToken ct)
    {
        int deleted = 0;

        foreach (var name in orphans)
        {
            try
            {
                var client = container.GetBlobClient(name);
                var resp = await client.DeleteIfExistsAsync(DeleteSnapshotsOption.IncludeSnapshots, cancellationToken: ct);

                if (resp.Value)
                    deleted++;
                else
                    LogBlobAlreadyAbsent(_logger, name);
            }
            catch (RequestFailedException ex)
            {
                LogErrorDeletingBlob(_logger, ex, name);
            }
        }

        return deleted;
    }

    private static IEnumerable<string> GetCleanupPrefixes()
        => BlobRules.ScenarioFolders;

    [LoggerMessage(Level = LogLevel.Information, Message = "OrphanPhotoCleanupBackgroundService disabled (Enabled=false).")]
    private static partial void LogOrphanPhotoCleanupBackgroundServiceDisabled(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "OrphanPhotoCleanupBackgroundService started. Interval: {Interval}, Grace: {Grace}, MaxDeletes: {Max}")]
    private static partial void LogOrphanPhotoCleanupBackgroundServiceStarted(ILogger logger, TimeSpan interval, TimeSpan grace, int max);

    [LoggerMessage(Level = LogLevel.Error, Message = "Error while executing orphan photo cleanup.")]
    private static partial void LogErrorWhileExecutingOrphanPhotoCleanup(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Information, Message = "OrphanPhotoCleanupBackgroundService stopped.")]
    private static partial void LogOrphanPhotoCleanupBackgroundServiceStopped(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Previous cleanup cycle still running – skipping this run.")]
    private static partial void LogPreviousCleanupCycleStillRunning(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Starting orphan photo check...")]
    private static partial void LogStartingOrphanPhotoCheck(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Cleanup finished. Duration {Elapsed} sec.")]
    private static partial void LogCleanupFinished(ILogger logger, double elapsed);

    [LoggerMessage(Level = LogLevel.Information, Message = "Container {Container} does not exist – cleanup skipped.")]
    private static partial void LogContainerDoesNotExist(ILogger logger, string container);

    [LoggerMessage(Level = LogLevel.Information, Message = "Total blob count in container {Count}, referenced in DB {Referenced}.")]
    private static partial void LogTotalBlobCountInContainerReferenced(ILogger logger, int count, int referenced);

    [LoggerMessage(Level = LogLevel.Information, Message = "No orphan blobs found for deletion.")]
    private static partial void LogNoOrphanBlobsFoundForDeletion(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Found {Count} orphan blobs for deletion (per-run limit {Limit}). DryRun={DryRun}")]
    private static partial void LogFoundOrphanBlobsForDeletion(ILogger logger, int count, int limit, bool dryRun);

    [LoggerMessage(Level = LogLevel.Information, Message = "Deleted {Deleted} of {Candidates} candidates.")]
    private static partial void LogDeletedOfCandidates(ILogger logger, int deleted, int candidates);

    [LoggerMessage(Level = LogLevel.Information, Message = "DryRun: orphan (not deleting) {BlobName}")]
    private static partial void LogDryRunOrphan(ILogger logger, string blobName);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Blob {Blob} already absent (possibly deleted in parallel).")]
    private static partial void LogBlobAlreadyAbsent(ILogger logger, string blob);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Error deleting blob {Blob}")]
    private static partial void LogErrorDeletingBlob(ILogger logger, Exception exception, string blob);
}

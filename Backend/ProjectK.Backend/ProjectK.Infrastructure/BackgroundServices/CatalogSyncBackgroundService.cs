using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProjectK.Common.Options.ProbesAndBadgesModule;
using ProjectK.Infrastructure.Integrations.Catalog;

namespace ProjectK.Infrastructure.BackgroundServices;

/// <summary>
/// Keeps <see cref="CatalogService"/> current. At startup it loads the copy on disk and, when there is
/// none, waits for the first fetch so the API does not open with an empty catalogue; when that fetch
/// fails too, it falls back to the copy built into the assembly. After that it asks the service
/// again every <see cref="CatalogOptions.RefreshMinutes"/>; an unchanged catalogue costs a 304. A
/// failed fetch keeps what is already loaded. Until the service has answered once (or a copy on disk
/// stands in for it), it retries sooner: one minute, doubling up to the normal interval.
/// </summary>
internal sealed partial class CatalogSyncBackgroundService : BackgroundService
{
    internal const string SeedResourceName = "ProjectK.Infrastructure.Catalog.Seed.json";
    internal static readonly TimeSpan FirstRetry = TimeSpan.FromMinutes(1);

    private readonly CatalogService _store;
    private readonly CatalogDownloadService _client;
    private readonly CatalogOptions _options;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<CatalogSyncBackgroundService> _logger;
    private readonly string _snapshotPath;
    private string? _etag;
    private bool _triedAtStart;
    private bool _hasServiceCopy;
    private int _failedRetries;

    public CatalogSyncBackgroundService(
        CatalogService store,
        CatalogDownloadService client,
        IOptions<CatalogOptions> options,
        IServiceScopeFactory scopeFactory,
        ILogger<CatalogSyncBackgroundService> logger)
    {
        _store = store;
        _client = client;
        _options = options.Value;
        _scopeFactory = scopeFactory;
        _logger = logger;
        _snapshotPath = Path.IsPathRooted(_options.SnapshotPath)
            ? _options.SnapshotPath
            : Path.Combine(AppContext.BaseDirectory, _options.SnapshotPath);
    }

    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        await LoadKraiNamesAsync(cancellationToken);
        LoadSnapshot();
        if (!_store.IsLoaded)
        {
            _triedAtStart = true;
            await RefreshAsync(cancellationToken);
            if (!_store.IsLoaded)
            {
                LoadSeed();
            }
        }

        await base.StartAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_triedAtStart)
        {
            await RefreshAsync(stoppingToken);
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(NextDelay(), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            await RefreshAsync(stoppingToken);
        }
    }

    /// <summary>
    /// The normal interval once the store holds the service's catalogue; before that a short retry
    /// that doubles with each failure and never exceeds the normal interval.
    /// </summary>
    internal TimeSpan NextDelay()
    {
        var interval = TimeSpan.FromMinutes(Math.Max(1, _options.RefreshMinutes));
        if (_hasServiceCopy)
        {
            return interval;
        }

        var retry = FirstRetry * Math.Pow(2, Math.Clamp(_failedRetries - 1, 0, 16));
        return retry < interval ? retry : interval;
    }

    /// <summary>One fetch. True when the store holds the service's current catalogue afterwards.</summary>
    internal async Task<bool> RefreshAsync(CancellationToken cancellationToken)
    {
        // Another instance may have added or renamed a край since; this one only hears of its own.
        await LoadKraiNamesAsync(cancellationToken);
        var refreshed = await FetchAsync(cancellationToken);
        if (refreshed)
        {
            _hasServiceCopy = true;
            _failedRetries = 0;
        }
        else if (!_hasServiceCopy)
        {
            _failedRetries++;
        }

        return refreshed;
    }

    private async Task<bool> FetchAsync(CancellationToken cancellationToken)
    {
        try
        {
            var fetched = await _client.FetchAsync(_store.IsLoaded ? _etag : null, cancellationToken);
            if (fetched is null)
            {
                LogCatalogueUnchanged(_logger, _store.State.Revision);
                return true;
            }

            var (body, etag) = fetched.Value;
            var state = CatalogMapping.ToState(CatalogDownloadService.Parse(body), _options.BaseUrl, DateTimeOffset.UtcNow);
            if (state.Badges.Count == 0 && state.Probes.Count == 0 && _store.IsLoaded)
            {
                LogTheCatalogueAnsweredWithNoAnd(_logger, _store.State.Revision);
                return false;
            }

            _store.Replace(state);
            _etag = etag;
            SaveSnapshot(body, etag);
            LogCatalogueRevisionLoadedFrom(_logger, state.Revision, _client.CatalogUrl, state.Badges.Count, state.Probes.Count);
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return false;
        }
        catch (Exception ex)
        {
            LogCouldNotFetchTheCatalogueFrom(_logger, ex, _client.CatalogUrl, _store.State.Revision, _store.State.Badges.Count);
            return false;
        }
    }

    /// <summary>The names the <c>Krais</c> table holds; until it answers, the seeded ones stand.</summary>
    private async Task LoadKraiNamesAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var names = await db.Krais.AsNoTracking()
                .Select(krai => new { krai.Code, krai.Name })
                .ToListAsync(cancellationToken);
            _store.NameAll(names.Select(krai => KeyValuePair.Create(krai.Code, krai.Name)));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The host is stopping; the names come with the next start.
        }
        catch (Exception ex)
        {
            LogCouldNotReadTheNames(_logger, ex);
        }
    }

    private void LoadSnapshot()
    {
        if (!File.Exists(_snapshotPath))
        {
            return;
        }

        try
        {
            var body = File.ReadAllBytes(_snapshotPath);
            var fetchedAt = new DateTimeOffset(File.GetLastWriteTimeUtc(_snapshotPath), TimeSpan.Zero);
            _store.Replace(CatalogMapping.ToState(CatalogDownloadService.Parse(body), _options.BaseUrl, fetchedAt));
            _etag = File.Exists(EtagPath) ? File.ReadAllText(EtagPath).Trim() : null;
            _hasServiceCopy = _store.IsLoaded;
            LogCatalogueRevisionLoadedFromFile(_logger, _store.State.Revision, _snapshotPath);
        }
        catch (Exception ex)
        {
            LogIgnoringTheUnreadableCatalogueCopyAt(_logger, ex, _snapshotPath);
        }
    }

    // The built-in copy is never written to disk: there it would pass for the service's answer on
    // the next start and slow the retries down to the normal interval.
    private void LoadSeed()
    {
        try
        {
            LoadBuiltIn(_store, _options.BaseUrl);
            LogTheCatalogueServiceDidNotAnswer(_logger, _store.State.Revision);
        }
        catch (Exception ex)
        {
            LogCouldNotLoadTheBuiltIn(_logger, ex);
        }
    }

    /// <summary>
    /// Puts the copy built into the assembly into the store. Also called by the demo seeder, which
    /// runs before any hosted service starts and would otherwise seed no probes and no вмілості.
    /// </summary>
    internal static void LoadBuiltIn(CatalogService store, string? baseUrl)
    {
        using var stream = typeof(CatalogSyncBackgroundService).Assembly.GetManifestResourceStream(SeedResourceName)
            ?? throw new InvalidOperationException($"The assembly carries no {SeedResourceName}.");
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        store.Replace(CatalogMapping.ToState(CatalogDownloadService.Parse(buffer.ToArray()), baseUrl ?? string.Empty, null));
    }

    private void SaveSnapshot(byte[] body, string? etag)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_snapshotPath)!);
            var temp = _snapshotPath + ".tmp";
            File.WriteAllBytes(temp, body);
            File.Move(temp, _snapshotPath, overwrite: true);
            if (etag is null)
            {
                File.Delete(EtagPath);
            }
            else
            {
                File.WriteAllText(EtagPath, etag);
            }
        }
        catch (Exception ex)
        {
            LogCouldNotSaveTheCatalogueCopy(_logger, ex, _snapshotPath);
        }
    }

    private string EtagPath => _snapshotPath + ".etag";

    [LoggerMessage(Level = LogLevel.Debug, Message = "Catalogue unchanged (revision {Revision}).")]
    private static partial void LogCatalogueUnchanged(ILogger logger, long revision);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The catalogue answered with no вмілості and no проби; keeping revision {Revision}.")]
    private static partial void LogTheCatalogueAnsweredWithNoAnd(ILogger logger, long revision);

    [LoggerMessage(Level = LogLevel.Information, Message = "Catalogue revision {Revision} loaded from {Url}: {Badges} вмілостей, {Probes} проб.")]
    private static partial void LogCatalogueRevisionLoadedFrom(ILogger logger, long revision, string url, int badges, int probes);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not fetch the catalogue from {Url}; keeping revision {Revision} ({Badges} вмілостей).")]
    private static partial void LogCouldNotFetchTheCatalogueFrom(ILogger logger, Exception exception, string url, long revision, int badges);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not read the краї names; вмілості keep the names they show.")]
    private static partial void LogCouldNotReadTheNames(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Information, Message = "Catalogue revision {Revision} loaded from {Path}.")]
    private static partial void LogCatalogueRevisionLoadedFromFile(ILogger logger, long revision, string path);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Ignoring the unreadable catalogue copy at {Path}.")]
    private static partial void LogIgnoringTheUnreadableCatalogueCopyAt(ILogger logger, Exception exception, string path);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The catalogue service did not answer; serving the built-in copy (revision {Revision}) until it does.")]
    private static partial void LogTheCatalogueServiceDidNotAnswer(ILogger logger, long revision);

    [LoggerMessage(Level = LogLevel.Error, Message = "Could not load the built-in catalogue copy; the catalogue stays empty until the service answers.")]
    private static partial void LogCouldNotLoadTheBuiltIn(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not save the catalogue copy to {Path}; the next restart fetches it again.")]
    private static partial void LogCouldNotSaveTheCatalogueCopy(ILogger logger, Exception exception, string path);
}

using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.ScoreModule;

namespace ProjectK.API.Hosting;

/// <summary>
/// Pays the first-request cost once the server is listening, instead of on the first person who
/// opens the dashboard. <c>/health</c> touches neither MediatR nor a single EF query, so
/// an instance could serve probes for a day and still be cold: on one B1 core the first dashboard
/// after a deploy took 13 s, almost all of it JIT and EF query compilation between fast SQL calls.
/// The reads use an empty key: EF caches a compiled query by its shape, not its parameter values.
/// </summary>
public sealed partial class StartupWarmUpService(
    IServiceProvider services,
    IHostApplicationLifetime lifetime,
    ILogger<StartupWarmUpService> logger)
    : BackgroundService
{
    /// <summary>On wherever an instance serves people; off locally and under tests, where it only adds noise.</summary>
    public static bool IsEnabled(IConfiguration configuration, IHostEnvironment environment) =>
        bool.TryParse(configuration["Startup:WarmUp"], out var configured)
            ? configured
            : !environment.IsDevelopment() && !environment.IsEnvironment("Testing") && !environment.IsEnvironment("E2E");

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var started = new TaskCompletionSource();
        using (lifetime.ApplicationStarted.Register(() => started.TrySetResult()))
        using (stoppingToken.Register(() => started.TrySetCanceled(stoppingToken)))
        {
            try
            {
                await started.Task;
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }

        var watch = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            using var scope = services.CreateScope();
            var provider = scope.ServiceProvider;

            provider.GetRequiredService<IMediator>();

            // The dashboard path: who the person is, where they belong, and the score book that
            // two of its tiles open.
            var members = provider.GetRequiredService<IMemberModule>();
            await members.FindByAccountAsync(Guid.Empty, stoppingToken);
            await members.GetLevelsAsync(Guid.Empty, stoppingToken);
            await provider.GetRequiredService<IKurinModule>().GetMembersInKurinAsync(Guid.Empty, stoppingToken);
            await provider.GetRequiredService<IKurinModule>().GetCurrentForAccountAsync(Guid.Empty, stoppingToken);
            await provider.GetRequiredService<IScoreModule>().WarmUpAsync(stoppingToken);

            LogWarmUpFinishedInMs(logger, watch.ElapsedMilliseconds);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The host is stopping before the warm-up finished; nothing is left to warm.
        }
        catch (Exception ex)
        {
            // A failed warm-up costs only the speed of the first request; it must not take the host down.
            LogWarmUpFailedAfterMs(logger, ex, watch.ElapsedMilliseconds);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Warm-up finished in {ElapsedMs} ms.")]
    private static partial void LogWarmUpFinishedInMs(ILogger logger, long elapsedMs);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Warm-up failed after {ElapsedMs} ms.")]
    private static partial void LogWarmUpFailedAfterMs(ILogger logger, Exception exception, long elapsedMs);
}

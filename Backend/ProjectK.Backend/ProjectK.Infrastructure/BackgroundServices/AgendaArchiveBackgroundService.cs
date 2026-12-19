using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ProjectK.Common.Enums.AgendaModule;

namespace ProjectK.Infrastructure.BackgroundServices;

/// <summary>
/// Once a day, by each kurin's own policy: done tasks that have sat on the board long enough move to
/// the archive, and archived tasks kept past the retention are deleted for good. A kurin that set
/// either period to empty keeps that step off. Events are never touched — the calendar is history.
/// </summary>
public partial class AgendaArchiveBackgroundService(
    IServiceProvider serviceProvider,
    ILogger<AgendaArchiveBackgroundService> logger,
    TimeProvider time)
    : BackgroundService
{
    private readonly TimeSpan _checkInterval = TimeSpan.FromHours(24);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await SweepAsync(time.GetUtcNow().UtcDateTime, stoppingToken);
            }
            catch (Exception ex)
            {
                LogErrorOccurredArchivingOrPurgingAgenda(logger, ex);
            }

            await Task.Delay(_checkInterval, stoppingToken);
        }
    }

    public async Task SweepAsync(DateTime nowUtc, CancellationToken cancellationToken)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var policies = await context.Kurins
            .Select(k => new { k.KurinKey, k.TaskAutoArchiveAfterDays, k.TaskArchivePurgeAfterDays })
            .ToListAsync(cancellationToken);

        int archived = 0, purged = 0;
        foreach (var policy in policies)
        {
            if (policy.TaskAutoArchiveAfterDays is { } archiveDays)
            {
                var doneBefore = nowUtc.AddDays(-archiveDays);
                archived += await context.AgendaItems
                    .Where(a => a.KurinKey == policy.KurinKey
                                && a.Kind == AgendaItemKind.Task
                                && a.ArchivedAtUtc == null
                                && a.Status == AgendaItemStatus.Done
                                && a.CompletedAtUtc != null
                                && a.CompletedAtUtc <= doneBefore)
                    .ExecuteUpdateAsync(s => s.SetProperty(a => a.ArchivedAtUtc, nowUtc), cancellationToken);
            }

            if (policy.TaskArchivePurgeAfterDays is { } purgeDays)
            {
                var archivedBefore = nowUtc.AddDays(-purgeDays);
                // Targets, parts and answers go with the task by cascade.
                purged += await context.AgendaItems
                    .Where(a => a.KurinKey == policy.KurinKey
                                && a.Kind == AgendaItemKind.Task
                                && a.ArchivedAtUtc != null
                                && a.ArchivedAtUtc <= archivedBefore)
                    .ExecuteDeleteAsync(cancellationToken);
            }
        }

        if (archived > 0 || purged > 0)
        {
            LogArchivedDoneTasksPurgedArchivedTasks(logger, archived, purged);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Error occurred archiving or purging agenda tasks.")]
    private static partial void LogErrorOccurredArchivingOrPurgingAgenda(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Information, Message = "Archived {Archived} done tasks, purged {Purged} archived tasks.")]
    private static partial void LogArchivedDoneTasksPurgedArchivedTasks(ILogger logger, int archived, int purged);
}

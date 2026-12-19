using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ProjectK.Infrastructure.Integrations.WebPush;

namespace ProjectK.Infrastructure.BackgroundServices;

/// <summary>
/// Sends the pushes the requests queued (<see cref="ChannelPushQueueService"/>), one notification at a time,
/// each in its own DI scope like a request of its own. Registered only when VAPID keys are
/// configured. A failure is logged and the next notification goes on; nothing here can reach back
/// into the request that raised it.
/// </summary>
public sealed partial class WebPushBackgroundService(
    ChannelPushQueueService queue,
    IServiceProvider serviceProvider,
    ILogger<WebPushBackgroundService> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        LogWebPushIsOn(logger);

        try
        {
            await foreach (var notification in queue.Reader.ReadAllAsync(stoppingToken))
            {
                try
                {
                    using var scope = serviceProvider.CreateScope();
                    var dispatcher = scope.ServiceProvider.GetRequiredService<WebPushDispatchService>();
                    await dispatcher.DeliverAsync(notification, stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    LogWebPushForNotificationFailed(logger, ex, notification.NotificationKey);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // The host is stopping; what is still queued is dropped with it.
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Web push is on.")]
    private static partial void LogWebPushIsOn(ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "Web push for notification {NotificationKey} failed.")]
    private static partial void LogWebPushForNotificationFailed(ILogger logger, Exception exception, Guid notificationKey);
}

using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.NotificationsModule;
using ProjectK.Common.Entities.NotificationsModule;
using ProjectK.Common.Enums.NotificationsModule;

namespace ProjectK.Infrastructure.Integrations.WebPush;

/// <summary>
/// Sends one notification to every device of its recipient and forgets the devices the push service
/// no longer knows (404/410) — a phone that dropped the app or was reset. Other failures are logged
/// and left: the next notification tries again, with no retry loop of its own.
/// </summary>
public sealed partial class WebPushDispatchService(
    IUnitOfWork unitOfWork,
    WebPushSendService sender,
    ILogger<WebPushDispatchService> logger)
{
    public async Task DeliverAsync(AppNotificationDto notification, CancellationToken cancellationToken)
    {
        var devices = await unitOfWork.WebPushSubscriptions.GetByUserAsync(notification.RecipientUserKey, cancellationToken);
        if (devices.Count == 0)
        {
            return;
        }

        var activeKurin = PushRouteRules.NeedsActiveKurin(notification)
            ? await unitOfWork.Users.GetActiveKurinKeyAsync(notification.RecipientUserKey, cancellationToken)
            : null;
        var payload = WebPushPayloadRules.Build(notification, PushRouteRules.For(notification, activeKurin));

        var gone = 0;
        foreach (var device in devices)
        {
            var outcome = await SendAsync(device, payload, cancellationToken);
            if (outcome == WebPushOutcome.Gone)
            {
                unitOfWork.WebPushSubscriptions.Delete(device, cancellationToken);
                gone++;
            }
        }

        if (gone > 0)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            LogWebPushForgotDevices(logger, gone);
        }
    }

    private async Task<WebPushOutcome> SendAsync(
        WebPushSubscription device,
        byte[] payload,
        CancellationToken cancellationToken)
    {
        try
        {
            var outcome = await sender.SendAsync(device, payload, cancellationToken);
            if (outcome == WebPushOutcome.Failed)
            {
                LogWebPushToWasRefused(logger, HostOf(device.Endpoint));
            }

            return outcome;
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException or CryptographicException)
        {
            // Keys that cannot be read will never work; the device subscribes again when it opens the app.
            LogWebPushUnusableKeys(logger, ex);
            return WebPushOutcome.Gone;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            LogWebPushToDidNotGo(logger, ex, HostOf(device.Endpoint));
            return WebPushOutcome.Failed;
        }
    }

    private static string HostOf(string endpoint) =>
        Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) ? uri.Host : "?";

    [LoggerMessage(Level = LogLevel.Information, Message = "Web push: forgot {Count} device(s) the push service no longer knows.")]
    private static partial void LogWebPushForgotDevices(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Web push to {Host} was refused.")]
    private static partial void LogWebPushToWasRefused(ILogger logger, string host);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Web push: the device's keys are unusable; forgetting it.")]
    private static partial void LogWebPushUnusableKeys(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Web push to {Host} did not go through.")]
    private static partial void LogWebPushToDidNotGo(ILogger logger, Exception exception, string host);
}

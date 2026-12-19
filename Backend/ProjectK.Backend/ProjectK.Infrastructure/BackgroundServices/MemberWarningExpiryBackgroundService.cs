using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;

namespace ProjectK.Infrastructure.BackgroundServices;

public partial class MemberWarningExpiryBackgroundService(
    IServiceProvider serviceProvider,
    ILogger<MemberWarningExpiryBackgroundService> logger)
    : BackgroundService
{
    private readonly TimeSpan _checkInterval = TimeSpan.FromHours(24);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        LogMemberWarningExpiryServiceIsStarting(logger);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ExpireWarningsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                LogErrorOccurredExecutingMemberWarningExpiry(logger, ex);
            }

            await Task.Delay(_checkInterval, stoppingToken);
        }

        LogMemberWarningExpiryServiceIsStopping(logger);
    }

    private async Task ExpireWarningsAsync(CancellationToken cancellationToken)
    {
        using var scope = serviceProvider.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var now = DateTime.UtcNow;

        var expiredWarningsCount = await unitOfWork.MemberWarnings.ExpireActiveWarningsAsync(now, cancellationToken);

        if (expiredWarningsCount > 0)
        {
            LogExpiredMemberWarnings(logger, expiredWarningsCount);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Member Warning Expiry Service is starting.")]
    private static partial void LogMemberWarningExpiryServiceIsStarting(ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "Error occurred executing Member Warning Expiry Service.")]
    private static partial void LogErrorOccurredExecutingMemberWarningExpiry(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Information, Message = "Member Warning Expiry Service is stopping.")]
    private static partial void LogMemberWarningExpiryServiceIsStopping(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Expired {Count} member warnings.")]
    private static partial void LogExpiredMemberWarnings(ILogger logger, int count);
}

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;

namespace ProjectK.Infrastructure.BackgroundServices;

public class MemberWarningExpiryBackgroundService(
    IServiceProvider serviceProvider,
    ILogger<MemberWarningExpiryBackgroundService> logger)
    : BackgroundService
{
    private readonly TimeSpan _checkInterval = TimeSpan.FromHours(24);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Member Warning Expiry Service is starting.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ExpireWarningsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error occurred executing Member Warning Expiry Service.");
            }

            await Task.Delay(_checkInterval, stoppingToken);
        }

        logger.LogInformation("Member Warning Expiry Service is stopping.");
    }

    private async Task ExpireWarningsAsync(CancellationToken cancellationToken)
    {
        using var scope = serviceProvider.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var now = DateTime.UtcNow;

        var expiredWarningsCount = await unitOfWork.MemberWarnings.ExpireActiveWarningsAsync(now, cancellationToken);

        if (expiredWarningsCount > 0)
        {
            logger.LogInformation("Expired {Count} member warnings.", expiredWarningsCount);
        }
    }
}

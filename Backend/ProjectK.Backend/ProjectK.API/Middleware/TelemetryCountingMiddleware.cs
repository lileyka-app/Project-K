using ProjectK.Infrastructure.Integrations.Telemetry;

namespace ProjectK.API.Middleware;

/// <summary>
/// Counts API requests and 5xx answers for the daily telemetry ping. <c>/health</c> is left out:
/// the container probe calls it every 15 seconds and would drown the real traffic.
/// </summary>
public sealed class TelemetryCountingMiddleware(RequestDelegate next, TelemetryCounterService counters)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments("/health", StringComparison.OrdinalIgnoreCase))
        {
            await next(context);
            return;
        }

        try
        {
            await next(context);
        }
        catch
        {
            counters.Count(StatusCodes.Status500InternalServerError);
            throw;
        }

        counters.Count(context.Response.StatusCode);
    }
}

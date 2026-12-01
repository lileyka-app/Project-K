using System.Diagnostics;

namespace ProjectK.API.Middleware;

/// <summary>
/// Feeds <see cref="RequestTimingService"/>. Leaves out what is not work: the probes themselves
/// (<c>/health</c>, the root) and CORS preflights, which answer in microseconds and would pull the
/// median down to nothing on a quiet day.
/// </summary>
public sealed class RequestTimingMiddleware(RequestDelegate next, RequestTimingService timings)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (!Counts(context.Request))
        {
            await next(context);
            return;
        }

        var started = Stopwatch.GetTimestamp();
        try
        {
            await next(context);
        }
        finally
        {
            timings.Record(Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        }
    }

    public static bool Counts(HttpRequest request) =>
        !HttpMethods.IsOptions(request.Method)
        && !HttpMethods.IsHead(request.Method)
        && request.Path != "/"
        && !request.Path.StartsWithSegments("/health", StringComparison.OrdinalIgnoreCase);
}

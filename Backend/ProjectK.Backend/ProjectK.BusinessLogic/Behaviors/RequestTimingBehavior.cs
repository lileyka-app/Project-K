using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace ProjectK.BusinessLogic.Behaviors;

/// <summary>
/// Logs how long each MediatR request takes end to end. Applies to every request
/// (no opt-in), and is registered outermost so the measured time includes the other behaviours.
/// </summary>
public sealed partial class RequestTimingBehavior<TRequest, TResponse>(
    ILogger<RequestTimingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            return await next(cancellationToken);
        }
        finally
        {
            stopwatch.Stop();
            LogHandledInMs(logger, typeof(TRequest).Name, stopwatch.ElapsedMilliseconds);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "{RequestName} handled in {ElapsedMilliseconds} ms")]
    private static partial void LogHandledInMs(ILogger logger, string requestName, long elapsedMilliseconds);
}

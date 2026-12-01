using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Extensions;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.API.Middleware;

public sealed class SecurityActivityMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IActivityLogService activityLogger)
    {
        if (context.User.GetUserKey() is { } userId)
        {
            var ip = context.Connection.RemoteIpAddress?.ToString();
            if (!string.IsNullOrWhiteSpace(ip))
            {
                activityLogger.TrackIpChange(userId, ip);
            }
        }

        await next(context);
    }
}

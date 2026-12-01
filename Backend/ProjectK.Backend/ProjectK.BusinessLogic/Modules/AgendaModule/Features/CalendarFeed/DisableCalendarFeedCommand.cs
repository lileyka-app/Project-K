using ProjectK.Common.Contracts.AgendaModule;
using ProjectK.Common.Dtos.AgendaModule;
using ProjectK.Common.Enums.AgendaModule;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Features.CalendarFeed;

/// <summary>Switches the link off at the person's own request. No notification: they did it themselves.</summary>
public sealed record DisableCalendarFeedCommand : IRequest<ServiceResult<CalendarFeedStatusDto>>;

internal sealed class DisableCalendarFeedCommandHandler(
    ICalendarFeedService feeds,
    ICurrentUserContext currentUser,
    IActivityLogService activityLogger)
    : IRequestHandler<DisableCalendarFeedCommand, ServiceResult<CalendarFeedStatusDto>>
{
    public async Task<ServiceResult<CalendarFeedStatusDto>> Handle(DisableCalendarFeedCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userKey)
        {
            return AgendaErrors.SignInRequired<CalendarFeedStatusDto>();
        }

        if (await feeds.RevokeActiveAsync(userKey, CalendarFeedRevokeReason.Disabled, cancellationToken))
        {
            activityLogger.LogAudit(
                action: "Account.CalendarFeedDisabled",
                actorUserId: userKey,
                targetUserId: userKey,
                reason: "Calendar subscription link turned off by its owner.");
        }

        var feed = await feeds.GetLatestForUserAsync(userKey, cancellationToken);
        return new ServiceResult<CalendarFeedStatusDto>(ResultType.Success, CalendarFeedMapping.ToDto(feed));
    }
}

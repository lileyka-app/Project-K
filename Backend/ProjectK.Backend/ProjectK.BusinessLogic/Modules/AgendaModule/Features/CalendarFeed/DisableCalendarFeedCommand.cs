using ProjectK.Common.Contracts.AgendaModule;
using ProjectK.Common.Dtos.AgendaModule;
using ProjectK.Common.Enums.AgendaModule;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Features.CalendarFeed;

/// <summary>Switches the link off at the person's own request. No notification: they did it themselves.</summary>
public sealed record DisableCalendarFeedCommand : IRequest<ServiceResult<CalendarFeedStatusDto>>;

internal sealed class DisableCalendarFeedCommandHandler : IRequestHandler<DisableCalendarFeedCommand, ServiceResult<CalendarFeedStatusDto>>
{
    private readonly ICalendarFeedService _feeds;
    private readonly ICurrentUserContext _currentUser;
    private readonly IActivityLogService _activityLogger;

    public DisableCalendarFeedCommandHandler(ICalendarFeedService feeds, ICurrentUserContext currentUser, IActivityLogService activityLogger)
    {
        _feeds = feeds;
        _currentUser = currentUser;
        _activityLogger = activityLogger;
    }

    public async Task<ServiceResult<CalendarFeedStatusDto>> Handle(DisableCalendarFeedCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not { } userKey)
        {
            return AgendaErrors.SignInRequired<CalendarFeedStatusDto>();
        }

        if (await _feeds.RevokeActiveAsync(userKey, CalendarFeedRevokeReason.Disabled, cancellationToken))
        {
            _activityLogger.LogAudit(
                action: "Account.CalendarFeedDisabled",
                actorUserId: userKey,
                targetUserId: userKey,
                reason: "Calendar subscription link turned off by its owner.");
        }

        var feed = await _feeds.GetLatestForUserAsync(userKey, cancellationToken);
        return new ServiceResult<CalendarFeedStatusDto>(ResultType.Success, CalendarFeedMapping.ToDto(feed));
    }
}

using MediatR;
using ProjectK.Common.Contracts.AgendaModule;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.AgendaModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Features.CalendarFeed;

/// <summary>
/// Issues the account's calendar link, replacing any earlier one: a calendar still subscribed to the
/// old link from then on shows only the notice that it is off.
/// </summary>
public sealed record IssueCalendarFeedCommand(bool IncludeSchedules, bool IncludeTasks) : IRequest<ServiceResult<IssuedCalendarFeedDto>>;

internal sealed class IssueCalendarFeedCommandHandler : IRequestHandler<IssueCalendarFeedCommand, ServiceResult<IssuedCalendarFeedDto>>
{
    private readonly ICalendarFeedService _feeds;
    private readonly ICurrentUserContext _currentUser;
    private readonly IActivityLogService _activityLogger;

    public IssueCalendarFeedCommandHandler(ICalendarFeedService feeds, ICurrentUserContext currentUser, IActivityLogService activityLogger)
    {
        _feeds = feeds;
        _currentUser = currentUser;
        _activityLogger = activityLogger;
    }

    public async Task<ServiceResult<IssuedCalendarFeedDto>> Handle(IssueCalendarFeedCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not { } userKey)
        {
            return AgendaErrors.SignInRequired<IssuedCalendarFeedDto>();
        }

        var token = SecretHashRules.NewToken();
        await _feeds.IssueAsync(userKey, SecretHashRules.Sha256Hex(token), request.IncludeSchedules, request.IncludeTasks, cancellationToken);

        _activityLogger.LogAudit(
            action: "Account.CalendarFeedIssued",
            actorUserId: userKey,
            targetUserId: userKey,
            reason: "Calendar subscription link issued; any earlier link revoked.");

        var feed = await _feeds.GetLatestForUserAsync(userKey, cancellationToken);
        return new ServiceResult<IssuedCalendarFeedDto>(ResultType.Success, new IssuedCalendarFeedDto
        {
            Token = token,
            Status = CalendarFeedMapping.ToDto(feed)
        });
    }
}

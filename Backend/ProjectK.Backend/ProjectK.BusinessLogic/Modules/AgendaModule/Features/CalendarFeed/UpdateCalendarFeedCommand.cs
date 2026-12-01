using ProjectK.Common.Contracts.AgendaModule;
using ProjectK.Common.Dtos.AgendaModule;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Features.CalendarFeed;

/// <summary>Changes what the live link carries. The link stays the same, so nobody has to subscribe again.</summary>
public sealed record UpdateCalendarFeedCommand(bool IncludeSchedules, bool IncludeTasks) : IRequest<ServiceResult<CalendarFeedStatusDto>>;

internal sealed class UpdateCalendarFeedCommandHandler(
    ICalendarFeedService feeds,
    ICurrentUserContext currentUser)
    : IRequestHandler<UpdateCalendarFeedCommand, ServiceResult<CalendarFeedStatusDto>>
{
    public async Task<ServiceResult<CalendarFeedStatusDto>> Handle(UpdateCalendarFeedCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userKey)
        {
            return AgendaErrors.SignInRequired<CalendarFeedStatusDto>();
        }

        if (!await feeds.UpdateOptionsAsync(userKey, request.IncludeSchedules, request.IncludeTasks, cancellationToken))
        {
            return ServiceResult<CalendarFeedStatusDto>.Failure(ResultType.NotFound, AgendaErrors.CalendarFeedNotFound, "There is no live calendar link to change.");
        }

        var feed = await feeds.GetLatestForUserAsync(userKey, cancellationToken);
        return new ServiceResult<CalendarFeedStatusDto>(ResultType.Success, CalendarFeedMapping.ToDto(feed));
    }
}

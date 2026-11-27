using ProjectK.Common.Enums.AgendaModule;

namespace ProjectK.Common.Dtos.AgendaModule;

/// <summary>A just-issued calendar link: the only answer that ever carries it.</summary>
public sealed record CalendarFeedLinkDto(string FeedUrl, CalendarFeedStatusDto Status);

/// <summary>Where the account's calendar link stands. The link itself is never in it: only its hash is kept.</summary>
public sealed class CalendarFeedStatusDto
{
    public CalendarFeedState State { get; set; }
    public bool IncludeSchedules { get; set; }
    public bool IncludeTasks { get; set; }
    public DateTime? CreatedUtc { get; set; }
    public DateTime? LastFetchedUtc { get; set; }
    public DateTime? RevokedUtc { get; set; }
    public CalendarFeedRevokeReason? RevokedReason { get; set; }
}

/// <summary>A freshly issued link: the only time its token leaves the server.</summary>
public sealed class IssuedCalendarFeedDto
{
    public string Token { get; set; } = string.Empty;
    public CalendarFeedStatusDto Status { get; set; } = new();
}

/// <summary>Body of <c>POST</c> and <c>PATCH api/me/calendar-feed</c>: what the link carries.</summary>
public sealed record CalendarFeedOptionsRequest(bool IncludeSchedules, bool IncludeTasks);

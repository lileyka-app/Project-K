using ProjectK.Common.Contracts.AgendaModule;
using ProjectK.Common.Entities.AgendaModule;
using ProjectK.Common.Enums.AgendaModule;

namespace ProjectK.Infrastructure.Persistence.Repositories.AgendaModule;

/// <inheritdoc />
public sealed class CalendarFeedService(
    AppDbContext appDbContext,
    DbContextOptions<AppDbContext> options,
    TimeProvider timeProvider)
    : ICalendarFeedService
{
    private static readonly TimeSpan FetchStampInterval = TimeSpan.FromHours(1);

    public Task<CalendarFeed?> FindByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default) =>
        appDbContext.CalendarFeeds
            .AsNoTracking()
            .FirstOrDefaultAsync(feed => feed.TokenHash == tokenHash, cancellationToken);

    public Task<CalendarFeed?> GetLatestForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        appDbContext.CalendarFeeds
            .AsNoTracking()
            .Where(feed => feed.UserId == userId)
            .OrderBy(feed => feed.RevokedAtUtc == null ? 0 : 1)
            .ThenByDescending(feed => feed.RevokedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

    /// <summary>
    /// Added through a context of its own, for the reason <see cref="IdentityModule.SessionService.IssueAsync"/>
    /// gives: the scoped context is shared with the unit of work.
    /// </summary>
    public async Task IssueAsync(Guid userId, string tokenHash, bool includeSchedules, bool includeTasks, CancellationToken cancellationToken = default)
    {
        await RevokeActiveAsync(userId, CalendarFeedRevokeReason.Reissued, cancellationToken);

        await using var context = new AppDbContext(options);
        context.CalendarFeeds.Add(new CalendarFeed
        {
            UserId = userId,
            TokenHash = tokenHash,
            IncludeSchedules = includeSchedules,
            IncludeTasks = includeTasks
        });
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> UpdateOptionsAsync(Guid userId, bool includeSchedules, bool includeTasks, CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;

        var updated = await appDbContext.CalendarFeeds
            .Where(feed => feed.UserId == userId && feed.RevokedAtUtc == null)
            .ExecuteUpdateAsync(
                feed => feed
                    .SetProperty(row => row.IncludeSchedules, includeSchedules)
                    .SetProperty(row => row.IncludeTasks, includeTasks)
                    .SetProperty(row => row.UpdatedDate, now),
                cancellationToken);

        return updated > 0;
    }

    public async Task<bool> RevokeActiveAsync(Guid userId, CalendarFeedRevokeReason reason, CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;

        var revoked = await appDbContext.CalendarFeeds
            .Where(feed => feed.UserId == userId && feed.RevokedAtUtc == null)
            .ExecuteUpdateAsync(
                feed => feed
                    .SetProperty(row => row.RevokedAtUtc, now)
                    .SetProperty(row => row.RevokedReason, reason),
                cancellationToken);

        return revoked > 0;
    }

    public async Task MarkFetchedAsync(Guid calendarFeedKey, CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var staleBefore = now - FetchStampInterval;

        await appDbContext.CalendarFeeds
            .Where(feed => feed.CalendarFeedKey == calendarFeedKey
                && (feed.LastFetchedAtUtc == null || feed.LastFetchedAtUtc < staleBefore))
            .ExecuteUpdateAsync(feed => feed.SetProperty(row => row.LastFetchedAtUtc, now), cancellationToken);
    }
}

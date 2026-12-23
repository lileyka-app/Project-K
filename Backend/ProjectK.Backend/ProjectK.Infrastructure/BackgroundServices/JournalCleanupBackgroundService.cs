using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.JournalModule;

namespace ProjectK.Infrastructure.BackgroundServices;

public partial class JournalCleanupBackgroundService(
    IServiceProvider serviceProvider,
    ILogger<JournalCleanupBackgroundService> logger)
    : BackgroundService
{
    private const int ReadNotificationRetentionDays = 7;
    private const int UnreadNotificationRetentionDays = 30;

    /// <summary>
    /// How long a dead session is kept. Long enough to answer "when did this session end", short
    /// enough that the table does not grow forever: refresh rotates on every call, so an active
    /// account leaves a spent row behind several times a day.
    /// </summary>
    private const int EndedSessionRetentionDays = 30;
    private const int RevokedCalendarFeedRetentionDays = 90;

    /// <summary>How long a duty someone hid from their «Справи» stays hidden at most; then it shows again if it still waits.</summary>
    internal const int DismissedDutyRetentionDays = 30;

    /// <summary>How long a request between kurins is kept once it was answered, withdrawn or lapsed; the membership keeps the history.</summary>
    internal const int ClosedMembershipRequestRetentionDays = 30;

    /// <summary>How long the kurin's journal keeps an entry: a year, the owner's decision.</summary>
    internal const int JournalRetentionDays = 365;

    /// <summary>
    /// Entries removed per statement. The first sweep after a release may face a year of entries at
    /// once, and one statement over all of them would hold its locks for as long as it takes.
    /// </summary>
    internal const int JournalDeleteBatchSize = 5000;
    private readonly TimeSpan _checkInterval = TimeSpan.FromHours(24);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        LogAuditCleanupServiceIsStarting(logger);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CleanupOldRecordsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                LogErrorOccurredExecutingAuditCleanupService(logger, ex);
            }

            await Task.Delay(_checkInterval, stoppingToken);
        }

        LogAuditCleanupServiceIsStopping(logger);
    }

    private async Task CleanupOldRecordsAsync(CancellationToken cancellationToken)
    {
        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var now = DateTime.UtcNow;
        var onboardingRetentionDate = now.AddDays(-30);
        var readNotificationRetentionDate = now.AddDays(-ReadNotificationRetentionDays);
        var unreadNotificationRetentionDate = now.AddDays(-UnreadNotificationRetentionDays);

        LogStartingDatabaseCleanupForRecordsOlder(logger);

        // 1. Cleanup Waitlist Entries (finished with, and > 30 days)
        var deletedWaitlistEntries = await SpentWaitlistEntries(dbContext, onboardingRetentionDate)
            .ExecuteDeleteAsync(cancellationToken);

        if (deletedWaitlistEntries > 0)
            LogCleanedUpOldWaitlistEntries(logger, deletedWaitlistEntries);

        // 2. Cleanup expired/used Invitations (> 30 days)
        var deletedInvitations = await dbContext.AccountInvitations
            .Where(i =>
                (i.UsedAtUtc.HasValue && i.UsedAtUtc < onboardingRetentionDate) ||
                (!i.UsedAtUtc.HasValue && i.ExpiresAtUtc < onboardingRetentionDate))
            .ExecuteDeleteAsync(cancellationToken);

        if (deletedInvitations > 0)
            LogCleanedUpOldInvitations(logger, deletedInvitations);

        // 3. Cleanup read notifications (> 7 days after read)
        var deletedReadNotifications = await dbContext.AppNotifications
            .Where(n => n.ReadAtUtc.HasValue && n.ReadAtUtc < readNotificationRetentionDate)
            .ExecuteDeleteAsync(cancellationToken);

        if (deletedReadNotifications > 0)
            LogCleanedUpOldReadAppNotifications(logger, deletedReadNotifications);

        // 4. Cleanup unread notifications (> 30 days after creation)
        var deletedUnreadNotifications = await dbContext.AppNotifications
            .Where(n => !n.ReadAtUtc.HasValue && n.CreatedAtUtc < unreadNotificationRetentionDate)
            .ExecuteDeleteAsync(cancellationToken);

        if (deletedUnreadNotifications > 0)
            LogCleanedUpOldUnreadAppNotifications(logger, deletedUnreadNotifications);

        // 5. Cleanup ended sessions: revoked a while ago, or expired on their own. A live session
        // is never touched — only rows that can no longer authenticate anyone.
        var sessionRetentionDate = now.AddDays(-EndedSessionRetentionDays);
        var deletedSessions = await dbContext.Sessions
            .Where(session =>
                (session.RevokedAtUtc.HasValue && session.RevokedAtUtc < sessionRetentionDate) ||
                session.ExpiresAtUtc < sessionRetentionDate)
            .ExecuteDeleteAsync(cancellationToken);

        if (deletedSessions > 0)
            LogCleanedUpEndedUserRefreshTokens(logger, deletedSessions);

        // 6. Cleanup revoked calendar links. Until then an old link answers with a notice that it is
        // off; after it, with 404, and a calendar app that still polls it gives up on its own.
        var calendarFeedRetentionDate = now.AddDays(-RevokedCalendarFeedRetentionDays);
        var deletedCalendarFeeds = await dbContext.CalendarFeeds
            .Where(feed => feed.RevokedAtUtc.HasValue && feed.RevokedAtUtc < calendarFeedRetentionDate)
            .ExecuteDeleteAsync(cancellationToken);

        if (deletedCalendarFeeds > 0)
            LogCleanedUpRevokedCalendarFeeds(logger, deletedCalendarFeeds);

        // 7. Cleanup the kurin's journal (> 365 days), a batch at a time.
        var deletedJournalEntries = await DeleteExpiredJournalAsync(
            dbContext, now.AddDays(-JournalRetentionDays), JournalDeleteBatchSize, cancellationToken);

        if (deletedJournalEntries > 0)
            LogCleanedUpOldKurinAuditEvents(logger, deletedJournalEntries);

        // 8. Cleanup duties people hid from their «Справи» (> 30 days)
        var deletedDismissals = await dbContext.DismissedDuties
            .Where(d => d.DismissedAtUtc < now.AddDays(-DismissedDutyRetentionDays))
            .ExecuteDeleteAsync(cancellationToken);

        if (deletedDismissals > 0)
            LogCleanedUpOldDismissedDuties(logger, deletedDismissals);

        // 9. Cleanup requests between kurins closed or lapsed more than 30 days ago
        var membershipRequestRetentionDate = now.AddDays(-ClosedMembershipRequestRetentionDays);
        var deletedRequests = await dbContext.MembershipTransfers
            .Where(r =>
                (r.DecidedAtUtc.HasValue && r.DecidedAtUtc < membershipRequestRetentionDate) ||
                (!r.DecidedAtUtc.HasValue && r.ExpiresAtUtc < membershipRequestRetentionDate))
            .ExecuteDeleteAsync(cancellationToken);

        if (deletedRequests > 0)
            LogCleanedUpClosedMembershipRequests(logger, deletedRequests);
    }

    /// <summary>
    /// Deletes journal entries older than <paramref name="cutoffUtc"/>, <paramref name="batchSize"/> per
    /// statement. The archive's entries stay: a deletion from the danger zone leaves nothing else behind.
    /// </summary>
    internal static async Task<int> DeleteExpiredJournalAsync(
        AppDbContext dbContext,
        DateTime cutoffUtc,
        int batchSize,
        CancellationToken cancellationToken)
    {
        var total = 0;
        int deleted;
        do
        {
            deleted = await dbContext.KurinJournalEntries
                .Where(entry => entry.OccurredAtUtc < cutoffUtc && entry.Area != JournalArea.Archive)
                .Take(batchSize)
                .ExecuteDeleteAsync(cancellationToken);
            total += deleted;
        }
        while (deleted == batchSize);

        return total;
    }

    /// <summary>
    /// Queue entries nobody is still waiting on. Two things make this narrower than "old and in a
    /// terminal status", and both were learned the hard way:
    /// <list type="bullet">
    /// <item><description><c>ApprovedForInvitation</c> is not terminal. Every invited person sits
    /// there for good — activation never moves them off it — so age alone said nothing about
    /// whether they were done.</description></item>
    /// <item><description>Deleting an entry deletes the invitations hanging off it, live ones
    /// included: the foreign key cascades in the database, and <c>ExecuteDelete</c> goes straight
    /// there. Accounts still waiting to activate lost their way in, thirty days after approval,
    /// with nothing left to resend and no record of them in the panel.</description></item>
    /// </list>
    /// So an approved entry survives for as long as an account is still waiting on it.
    /// </summary>
    internal static IQueryable<WaitlistEntry> SpentWaitlistEntries(AppDbContext dbContext, DateTime retentionDate)
        => dbContext.WaitlistEntries.Where(entry =>
            (entry.VerificationStatus == WaitlistVerificationStatus.Rejected
                && entry.ReviewedAtUtc < retentionDate)
            || (entry.VerificationStatus == WaitlistVerificationStatus.ApprovedForInvitation
                && entry.ApprovedAtUtc < retentionDate
                && !dbContext.Users.Any(user =>
                    user.Email == entry.Email
                    && user.OnboardingStatus == OnboardingStatus.PendingActivation)));

    [LoggerMessage(Level = LogLevel.Information, Message = "Audit Cleanup Service is starting.")]
    private static partial void LogAuditCleanupServiceIsStarting(ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "Error occurred executing Audit Cleanup Service.")]
    private static partial void LogErrorOccurredExecutingAuditCleanupService(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Information, Message = "Audit Cleanup Service is stopping.")]
    private static partial void LogAuditCleanupServiceIsStopping(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Starting database cleanup for records older than retention policies.")]
    private static partial void LogStartingDatabaseCleanupForRecordsOlder(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Cleaned up {Count} old WaitlistEntries.")]
    private static partial void LogCleanedUpOldWaitlistEntries(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Information, Message = "Cleaned up {Count} old Invitations.")]
    private static partial void LogCleanedUpOldInvitations(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Information, Message = "Cleaned up {Count} old read AppNotifications.")]
    private static partial void LogCleanedUpOldReadAppNotifications(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Information, Message = "Cleaned up {Count} old unread AppNotifications.")]
    private static partial void LogCleanedUpOldUnreadAppNotifications(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Information, Message = "Cleaned up {Count} ended UserRefreshTokens.")]
    private static partial void LogCleanedUpEndedUserRefreshTokens(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Information, Message = "Cleaned up {Count} revoked CalendarFeeds.")]
    private static partial void LogCleanedUpRevokedCalendarFeeds(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Information, Message = "Cleaned up {Count} old KurinAuditEvents.")]
    private static partial void LogCleanedUpOldKurinAuditEvents(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Information, Message = "Cleaned up {Count} old DismissedDuties.")]
    private static partial void LogCleanedUpOldDismissedDuties(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Information, Message = "Cleaned up {Count} closed MembershipRequests.")]
    private static partial void LogCleanedUpClosedMembershipRequests(ILogger logger, int count);
}

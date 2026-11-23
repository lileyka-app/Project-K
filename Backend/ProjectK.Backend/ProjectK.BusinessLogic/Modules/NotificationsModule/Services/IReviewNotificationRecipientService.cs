using ProjectK.Common.Enums.NotificationsModule;

namespace ProjectK.BusinessLogic.Modules.NotificationsModule.Services;

/// <summary>Who is told that something in a kurin waits on a reviewer.</summary>
internal interface IReviewNotificationRecipientService
{
    /// <summary>
    /// The accounts that may act on <paramref name="subject"/> for a member of
    /// <paramref name="groupKey"/> in <paramref name="kurinKey"/>, without
    /// <paramref name="excludedUserKey"/> (the one who caused it).
    /// </summary>
    Task<IReadOnlyCollection<Guid>> ResolveAsync(
        ReviewSubject subject,
        Guid kurinKey,
        Guid? groupKey,
        Guid? excludedUserKey,
        CancellationToken cancellationToken = default);
}

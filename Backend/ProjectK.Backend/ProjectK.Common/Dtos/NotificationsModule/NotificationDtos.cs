using ProjectK.Common.Enums.NotificationsModule;

namespace ProjectK.Common.Dtos.NotificationsModule;

public class AppNotificationDto
{
    public Guid NotificationKey { get; set; }
    public Guid RecipientUserKey { get; set; }
    public AppNotificationType Type { get; set; }
    public AppNotificationSeverity Severity { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string? EntityType { get; set; }
    public Guid? EntityKey { get; set; }
    public string? Route { get; set; }
    public string? PayloadJson { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? ReadAtUtc { get; set; }
    public Guid? ActorUserKey { get; set; }
    public string? DeduplicationKey { get; set; }
    public DateTime? ExpiresAtUtc { get; set; }
    public bool IsRead => ReadAtUtc.HasValue;
}

public sealed class NotificationRequest
{
    public Guid RecipientUserKey { get; set; }
    public AppNotificationType Type { get; set; }
    public AppNotificationSeverity Severity { get; set; } = AppNotificationSeverity.Info;
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string? EntityType { get; set; }
    public Guid? EntityKey { get; set; }
    public string? Route { get; set; }
    public string? PayloadJson { get; set; }
    public Guid? ActorUserKey { get; set; }
    public string? DeduplicationKey { get; set; }
    public DateTime? ExpiresAtUtc { get; set; }
}

public sealed class NotificationListRequest
{
    public bool UnreadOnly { get; set; }
    public int Take { get; set; } = 50;
}

/// <summary>
/// What a computer shows for «Встановити на телефон»: the phone app's install page, and a QR code
/// of it for the phone's camera.
/// </summary>
public class PhoneAppInstallCodeDto
{
    public string Url { get; set; } = string.Empty;

    /// <summary>A PNG <c>data:</c> URL of the code for <see cref="Url"/>.</summary>
    public string QrCode { get; set; } = string.Empty;
}

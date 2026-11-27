namespace ProjectK.Common.Dtos.NotificationsModule;

/// <summary>The server's VAPID public key (base64url), or <c>null</c> when push is not set up here.</summary>
public sealed class WebPushPublicKeyDto
{
    public string? PublicKey { get; set; }
}

public sealed class WebPushKeysDto
{
    public string? P256dh { get; set; }
    public string? Auth { get; set; }
}

/// <summary>A browser's <c>PushSubscription.toJSON()</c>, as the PWA posts it.</summary>
public sealed class WebPushSubscriptionRequest
{
    public string? Endpoint { get; set; }
    public WebPushKeysDto? Keys { get; set; }
}

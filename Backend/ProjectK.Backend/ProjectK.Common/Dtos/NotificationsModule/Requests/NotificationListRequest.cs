namespace ProjectK.Common.Dtos.NotificationsModule.Requests;

public sealed class NotificationListRequest
{
    public bool UnreadOnly { get; set; }
    public int Take { get; set; } = 50;
}

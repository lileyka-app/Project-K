namespace ProjectK.BusinessLogic.Modules.NotificationsModule.Rules;

/// <summary>Where a notice about a request between kurins opens on the client.</summary>
internal static class MembershipTransferNoticeRules
{
    public const string Route = "/kurin/registry/transfers";

    /// <summary>Where a person answers a kurin's invitation themself.</summary>
    public const string PersonRoute = "/invitations";
}

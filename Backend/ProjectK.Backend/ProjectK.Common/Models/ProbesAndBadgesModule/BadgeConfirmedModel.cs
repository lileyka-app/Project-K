namespace ProjectK.Common.Models.ProbesAndBadgesModule;

/// <summary>A вмілість confirmed to someone of the kurin, and when.</summary>
public sealed record BadgeConfirmedModel(Guid MemberKey, string BadgeId, DateTime ConfirmedAtUtc);

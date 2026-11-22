namespace ProjectK.Common.Models.ProbesAndBadgesModule;

/// <summary>A quarter of вкладка that one membership closed with nothing owed, and the day it closed.</summary>
public sealed record PaidQuarterModel(Guid MembershipKey, int QuarterIndex, DateOnly LastDay);

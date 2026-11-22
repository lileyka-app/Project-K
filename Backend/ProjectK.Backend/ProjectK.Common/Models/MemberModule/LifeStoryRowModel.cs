namespace ProjectK.Common.Models.MemberModule;

/// <summary>A line: when, what, and whatever else names it — the kurin, the комендант, a note.</summary>
public sealed record LifeStoryRowModel(string When, string What, string? Detail);

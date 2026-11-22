namespace ProjectK.Common.Models.MemberModule;

/// <summary>One part of the story — «Членства», «Ролі», «Вишколи». An empty one is left out.</summary>
public sealed record LifeStorySectionModel(string Title, IReadOnlyList<LifeStoryRowModel> Rows);

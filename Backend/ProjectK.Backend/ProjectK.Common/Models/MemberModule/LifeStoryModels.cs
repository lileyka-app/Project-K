namespace ProjectK.Common.Models.MemberModule;

/// <summary>
/// The person's whole пластовий шлях as one document: where they stood, what they became and did,
/// section by section, oldest first. Words are settled when it is assembled, so the renderer only draws.
/// </summary>
public sealed record LifeStoryDataModel(
    string FullName,
    DateTime GeneratedAtUtc,
    IReadOnlyList<LifeStorySectionModel> Sections);

/// <summary>The rendered life story and the name it downloads under.</summary>
public sealed record LifeStoryPdfModel(byte[] Content, string FileName);

/// <summary>A line: when, what, and whatever else names it — the kurin, the комендант, a note.</summary>
public sealed record LifeStoryItemModel(string When, string What, string? Detail);

/// <summary>One part of the story — «Членства», «Ролі», «Вишколи». An empty one is left out.</summary>
public sealed record LifeStorySectionModel(string Title, IReadOnlyList<LifeStoryItemModel> Rows);

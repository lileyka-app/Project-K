namespace ProjectK.Common.Models.MemberModule;

/// <summary>The rendered life story and the name it downloads under.</summary>
public sealed record LifeStoryPdfModel(byte[] Content, string FileName);

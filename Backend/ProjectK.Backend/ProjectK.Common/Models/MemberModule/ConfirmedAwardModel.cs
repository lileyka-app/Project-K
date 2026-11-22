using ProjectK.Common.Enums.MemberModule;

namespace ProjectK.Common.Models.MemberModule;

/// <summary>
/// One confirmed відзначення and when it was earned: an УПЮ one by <see cref="Level"/>, a senior one
/// by <see cref="CatalogId"/>.
/// </summary>
public sealed record ConfirmedAwardModel(MemberAwardLevel? Level, string? CatalogId, DateTime DateAcquired);

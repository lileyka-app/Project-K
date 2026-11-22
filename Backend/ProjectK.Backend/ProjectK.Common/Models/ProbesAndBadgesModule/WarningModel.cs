using ProjectK.Common.Enums.MemberModule;

namespace ProjectK.Common.Models.ProbesAndBadgesModule;

/// <summary>A пересторога in force: whose, what level, since when.</summary>
public sealed record WarningModel(Guid MemberKey, MemberWarningLevel Level, DateTime IssuedAtUtc);

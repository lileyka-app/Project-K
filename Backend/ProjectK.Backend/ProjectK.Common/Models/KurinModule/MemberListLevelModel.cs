using ProjectK.Common.Enums.Shared;

namespace ProjectK.Common.Models.KurinModule;

/// <summary>A ступінь a person on a roster reached, with the date, as stored.</summary>
public sealed record MemberListLevelModel(
    Guid PlastLevelHistoryKey,
    Guid MemberKey,
    PlastLevel PlastLevel,
    DateOnly DateAchieved,
    bool IsPlastunka);

using ProjectK.Common.Enums.Shared;

namespace ProjectK.Common.Models.MemberModule;

/// <summary>A senior ступінь a person entered for themselves that still waits for the Звʼязковий, as stored.</summary>
public sealed record WaitingLevelModel(Guid MemberKey, Guid PlastLevelHistoryKey, PlastLevel PlastLevel, DateOnly DateAchieved);

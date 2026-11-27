using ProjectK.Common.Enums.ScoreModule;

namespace ProjectK.Common.Models.ScoreModule;

/// <summary>Points earned once: who, for which гурток (if any), from where, when.</summary>
public sealed record ScorePointsModel(Guid MembershipKey, Guid? GroupKey, ScoreSource Source, int Points, DateOnly On);

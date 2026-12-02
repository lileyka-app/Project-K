using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.ScoreModule;

namespace ProjectK.Common.Dtos.ScoreModule;

public sealed record GroupScoreDto
{
    public required Guid GroupKey { get; init; }
    public required Guid KurinKey { get; init; }
    public required string GroupName { get; init; }
    public required ScoreAlgorithm Algorithm { get; init; }
    public required ScorePeriodDto Period { get; init; }
    public required ScorePeriodsDto Periods { get; init; }
    public required ScoreGroupRowDto Standing { get; init; }
    public required int GroupCount { get; init; }
    public required IReadOnlyList<ScoreMemberRowDto> People { get; init; }
    public required IReadOnlyList<ScoreEntryDto> Entries { get; init; }
    public required IReadOnlyList<ScoreItemDto> Items { get; init; }
    public required bool CanScore { get; init; }
}

public sealed record KurinScoreDto
{
    public required Guid KurinKey { get; init; }
    public required ScoreAlgorithm Algorithm { get; init; }
    public required ScorePeriodDto Period { get; init; }
    public required ScorePeriodsDto Periods { get; init; }
    public required IReadOnlyList<ScoreGroupRowDto> Groups { get; init; }

    /// <summary>False for a senior kurin: it has no гуртки, so the table is of people, <see cref="People"/>.</summary>
    public required bool HasGroups { get; init; }

    /// <summary>Each person's points, best first; filled only where the kurin has no гуртки.</summary>
    public required IReadOnlyList<ScoreMemberRowDto> People { get; init; }

    public required KurinScoreViewerDto Viewer { get; init; }
}

/// <summary>Everything the суддя куреня sets: how the kurin scores and what things are worth.</summary>
public sealed record KurinScoreSettingsDto
{
    public required Guid KurinKey { get; init; }
    public required ScoreAlgorithm Algorithm { get; init; }
    /// <summary>Every group of events, with what being at one of its events is worth (0 when nothing set).</summary>
    public required IReadOnlyList<ScoreAttendanceRateDto> AttendanceRates { get; init; }
    public required IReadOnlyList<ScoreRuleDto> Rules { get; init; }
    public required IReadOnlyList<ScoreItemDto> Items { get; init; }
    public required IReadOnlyList<ScoreStageDto> Stages { get; init; }
}

public sealed record KurinScoreViewerDto
{
    /// <summary>May score somewhere in the kurin — a sheet is theirs to open.</summary>
    public required bool CanScore { get; init; }
    public required bool CanManage { get; init; }
}

/// <summary>The person's own points this пластовий рік in one kurin, and where their гурток stands.</summary>
public sealed record MyScoreDto
{
    public required MyKurinRefDto Kurin { get; init; }
    public required Guid GroupKey { get; init; }
    public required string GroupName { get; init; }
    public required string PeriodLabel { get; init; }
    public required int Total { get; init; }
    public required IReadOnlyDictionary<ScoreSource, int> BySource { get; init; }
    public required int GroupPlace { get; init; }
    public required int GroupCount { get; init; }
    public required decimal GroupScore { get; init; }
    public required ScoreAlgorithm Algorithm { get; init; }
}

public sealed record ScoreEntryDto
{
    public required Guid ScoreEntryKey { get; init; }
    public required Guid? MembershipKey { get; init; }
    public required Guid? MemberKey { get; init; }
    public required string? MemberName { get; init; }
    public required Guid? GroupKey { get; init; }
    public required string GroupName { get; init; }
    /// <summary>Given to the гурток as a whole, not to a person in it.</summary>
    public required bool IsForGroup { get; init; }
    public required Guid? ScoreItemKey { get; init; }
    public required string? ItemName { get; init; }
    public required int Points { get; init; }
    public required string? Reason { get; init; }
    public required Guid? AgendaItemKey { get; init; }
    public required DateTime? OccurrenceStartUtc { get; init; }
    public required DateOnly OccurredOn { get; init; }
    public required string? CreatedByName { get; init; }
    public required DateTime CreatedAtUtc { get; init; }
}

/// <summary>One гурток's row in the kurin's table.</summary>
public sealed record ScoreGroupRowDto
{
    public required Guid GroupKey { get; init; }
    public required string GroupName { get; init; }
    public required int Place { get; init; }
    public required decimal Score { get; init; }
    public required decimal OtherScore { get; init; }
    public required int YouthPoints { get; init; }
    public required decimal YouthCount { get; init; }
    public required decimal Average { get; init; }
    public required int GroupPoints { get; init; }
    /// <summary>Whether the caller may open the гурток's own page.</summary>
    public required bool CanOpen { get; init; }
}

public sealed record ScoreItemDto
{
    public required Guid ScoreItemKey { get; init; }
    public required string Name { get; init; }
    public required int Points { get; init; }
    public required bool IsArchived { get; init; }
}

public sealed record ScoreMemberRowDto
{
    public required Guid MembershipKey { get; init; }
    public required Guid MemberKey { get; init; }
    public required string FullName { get; init; }

    /// <summary>A пластунка: her standing reads «переведена», «вибула».</summary>
    public bool IsPlastunka { get; init; }

    /// <summary><c>Current</c> in the гурток, <c>Moved</c> to another, or <c>Left</c> the kurin.</summary>
    public required string Standing { get; init; }
    public required int Total { get; init; }
    public required IReadOnlyDictionary<ScoreSource, int> BySource { get; init; }
}

public sealed record ScorePeriodDto
{
    /// <summary><c>Year</c> or <c>Stage</c>.</summary>
    public required string Kind { get; init; }
    public required int? Year { get; init; }
    public required Guid? StageKey { get; init; }
    public required string Label { get; init; }
    public required DateOnly From { get; init; }
    public required DateOnly To { get; init; }
}

public sealed record ScorePeriodsDto
{
    public required IReadOnlyList<ScorePeriodDto> Years { get; init; }
    public required IReadOnlyList<ScorePeriodDto> Stages { get; init; }
}

public sealed record ScoreRuleDto
{
    public required ScoreSource Source { get; init; }
    public required int Variant { get; init; }
    public required DateOnly FromDate { get; init; }
    public required int Points { get; init; }
}

public sealed record ScoreStageDto
{
    public required Guid ScoreStageKey { get; init; }
    public required string Name { get; init; }
    public required DateOnly FromDate { get; init; }
    public required DateOnly ToDate { get; init; }
}

/// <summary>Which days a read totals: a пластовий рік by its start year, or a stage. Neither means the current year.</summary>
public sealed class ScorePeriodRequest
{
    public int? Year { get; set; }
    public Guid? StageKey { get; set; }
}

public sealed class SetScoreAlgorithmRequest
{
    public ScoreAlgorithm Algorithm { get; set; }
}

/// <summary>What an automatic source is worth from a day on; zero turns it off from then.</summary>
public sealed class SetScoreRuleRequest
{
    public ScoreSource Source { get; set; }

    /// <summary>The level for a пересторога; 0 otherwise.</summary>
    public int Variant { get; set; }

    public DateOnly FromDate { get; set; }
    public int Points { get; set; }
}

/// <summary>
/// Points by hand: to a person or to a гурток (one of the two), as a position from the list or as a
/// free amount with a reason, at an event (then with its occurrence) or not.
/// </summary>
public sealed class UpsertScoreEntryRequest
{
    public Guid? MembershipKey { get; set; }
    public Guid? GroupKey { get; set; }
    public Guid? ScoreItemKey { get; set; }
    public int? Points { get; set; }
    public string? Reason { get; set; }
    public Guid? AgendaItemKey { get; set; }
    public DateTime? OccurrenceStartUtc { get; set; }
    public DateOnly OccurredOn { get; set; }
}

public sealed class UpsertScoreItemRequest
{
    public string Name { get; set; } = string.Empty;
    public int Points { get; set; }
    public bool IsArchived { get; set; }
}

public sealed class UpsertScoreStageRequest
{
    public string Name { get; set; } = string.Empty;
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
}

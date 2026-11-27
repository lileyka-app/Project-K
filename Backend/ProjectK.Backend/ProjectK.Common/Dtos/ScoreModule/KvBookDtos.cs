namespace ProjectK.Common.Dtos.ScoreModule;

public sealed record KvBookCriterionDto
{
    public required Guid PrivateScoreCriterionKey { get; init; }
    public required string Name { get; init; }
    public required bool IsArchived { get; init; }
}

public sealed record KvBookDto
{
    public required Guid KurinKey { get; init; }
    public required ScorePeriodDto Period { get; init; }
    public required ScorePeriodsDto Periods { get; init; }
    public required IReadOnlyList<KvBookCriterionDto> Criteria { get; init; }
    public required IReadOnlyList<KvBookMemberDto> People { get; init; }
    public required IReadOnlyList<KvBookEntryDto> Entries { get; init; }
}

public sealed record KvBookEntryDto
{
    public required Guid PrivateScoreEntryKey { get; init; }
    public required Guid MembershipKey { get; init; }
    public required Guid MemberKey { get; init; }
    public required string MemberName { get; init; }
    public required Guid? PrivateScoreCriterionKey { get; init; }
    public required string? CriterionName { get; init; }
    public required int Points { get; init; }
    public required string? Note { get; init; }
    public required DateOnly OccurredOn { get; init; }
    public required string? CreatedByName { get; init; }
    public required DateTime CreatedAtUtc { get; init; }
}

/// <summary>One youth as the КВ sees them: the public points as the ground, the private ones on top.</summary>
public sealed record KvBookMemberDto
{
    public required Guid MembershipKey { get; init; }
    public required Guid MemberKey { get; init; }
    public required string FullName { get; init; }
    public required Guid? GroupKey { get; init; }
    public required string GroupName { get; init; }
    public required int PublicTotal { get; init; }
    public required int PrivateTotal { get; init; }
    public required IReadOnlyDictionary<Guid, int> ByCriterion { get; init; }
    /// <summary>What was written with no criterion.</summary>
    public required int Uncategorised { get; init; }
}

public sealed class UpsertKvBookCriterionRequest
{
    public string Name { get; set; } = string.Empty;
    public bool IsArchived { get; set; }
}

/// <summary>Points the КВ gives a youth among themselves: for a criterion of theirs or just with a note.</summary>
public sealed class UpsertKvBookEntryRequest
{
    public Guid MembershipKey { get; set; }
    public Guid? PrivateScoreCriterionKey { get; set; }
    public int Points { get; set; }
    public string? Note { get; set; }
    public DateOnly OccurredOn { get; set; }
}

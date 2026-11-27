namespace ProjectK.Common.Dtos.ScoreModule;

public sealed record KvBookDto
{
    public required Guid KurinKey { get; init; }
    public required ScorePeriodDto Period { get; init; }
    public required ScorePeriodsDto Periods { get; init; }
    public required IReadOnlyList<KvBookCriterionDto> Criteria { get; init; }
    public required IReadOnlyList<KvBookMemberDto> People { get; init; }
    public required IReadOnlyList<KvBookEntryDto> Entries { get; init; }
}

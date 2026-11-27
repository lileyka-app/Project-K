namespace ProjectK.Common.Dtos.ScoreModule;

public sealed record KvBookCriterionDto
{
    public required Guid PrivateScoreCriterionKey { get; init; }
    public required string Name { get; init; }
    public required bool IsArchived { get; init; }
}

namespace ProjectK.Common.Dtos.DuesModule;

public sealed record DuesAmountDto
{
    public required decimal Stanytsia { get; init; }
    public required decimal Krai { get; init; }
    public required decimal Kurin { get; init; }
    public required decimal Group { get; init; }
    public required decimal Total { get; init; }
}

public sealed record PlastYearDto
{
    public required int StartYear { get; init; }
    public required string Label { get; init; }
    public required IReadOnlyList<QuarterDto> Quarters { get; init; }
}

public sealed record QuarterDto
{
    public required int Year { get; init; }
    public required int Number { get; init; }
}

/// <summary>A calendar quarter as the client names it.</summary>
public sealed class QuarterRequest
{
    public int Year { get; set; }
    public int Number { get; set; }
}

namespace ProjectK.Common.Dtos.ProbesAndBadgesModule;

public sealed record ProbeSectionDto(string Id, string Code, string Title, IReadOnlyList<ProbePointDto> Points);

namespace ProjectK.Common.Dtos.DuesModule;

public sealed record DuesMemberDto
{
    public required Guid MemberKey { get; init; }
    public required string FullName { get; init; }
}

using ProjectK.Common.Enums.MemberModule;

namespace ProjectK.Common.Dtos.MemberModule;

public class MemberWarningDto
{
    public Guid MemberWarningKey { get; set; }
    public Guid MemberKey { get; set; }
    public MemberWarningLevel Level { get; set; }
    public DateTime IssuedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public Guid IssuedByUserKey { get; set; }
    public Guid? RevokedByUserKey { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
}

/// <summary>What the viewer may do with this person's warnings.</summary>
/// <param name="Give">The levels (1–3) the caller may give.</param>
/// <param name="Cancel">Whose перестороги the caller may cancel.</param>
public sealed record WarningAbilitiesDto(IReadOnlyList<int> Give, WarningCancelAbility Cancel);

public class AssignMemberWarningRequest
{
    public MemberWarningLevel Level { get; set; }
}

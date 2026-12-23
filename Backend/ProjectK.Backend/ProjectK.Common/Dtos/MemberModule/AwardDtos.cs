using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Enums.ProbesAndBadgesModule;

namespace ProjectK.Common.Dtos.MemberModule;

/// <summary>What the viewer may do with this person's awards.</summary>
/// <param name="Confirm">The levels (1–4) the caller may confirm.</param>
/// <param name="Remove">Whether the caller may remove a confirmed award or someone else's submission.</param>
public sealed record AwardAbilitiesDto(IReadOnlyList<int> Confirm, bool Remove);

/// <summary>What the viewer may do with this person's вмілості.</summary>
/// <param name="Review">Confirm or return a submitted вмілість.</param>
public sealed record BadgeAbilitiesDto(bool Review);

public class MemberAwardDto
{
    public Guid MemberAwardKey { get; set; }
    public Guid MemberKey { get; set; }
    public Guid KurinKey { get; set; }
    /// <summary>An УПЮ відзначення's level; null for a senior one.</summary>
    public MemberAwardLevel? Level { get; set; }

    /// <summary>A senior відзначення's catalogue id; null for an УПЮ one.</summary>
    public string? CatalogId { get; set; }
    public DateTime DateAcquired { get; set; }
    public string? Note { get; set; }

    /// <summary>The person pinned it to the front of their card.</summary>
    public bool IsPinned { get; set; }
    public BadgeProgressStatus Status { get; set; }
    public string? ImageUrl { get; set; }
    public DateTime? SubmittedAtUtc { get; set; }
    public Guid? SubmittedByUserKey { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public Guid? ReviewedByUserKey { get; set; }
}

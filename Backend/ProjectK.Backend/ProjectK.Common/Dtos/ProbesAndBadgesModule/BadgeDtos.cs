using ProjectK.Common.Enums.ProbesAndBadgesModule;

namespace ProjectK.Common.Dtos.ProbesAndBadgesModule;

/// <summary>
/// A вмілість as Lilejka has always shown it, plus the catalogue's own pieces the badge card shows.
/// <see cref="SeekerRequirements"/> still carries the requirements and the author as one text, so
/// clients that read only it keep working.
/// </summary>
public sealed record BadgeDto(
    string Id,
    string Title,
    string ImagePath,
    string Country,
    string Specialization,
    string Status,
    int? Level,
    string LastUpdated,
    string SeekerRequirements,
    string InstructorRequirements,
    IReadOnlyList<string> FixNotes,
    IReadOnlyList<BadgeRequirementDto> Requirements,
    string Author,
    IReadOnlyList<string> Ulady)
{
    /// <summary>The catalogue's code of the край the вмілість belongs to; empty when the catalogue names none.</summary>
    public string KraiCode { get; init; } = string.Empty;
}

/// <summary>A вмілість a person works on, with its status history; the member's name and photo only in the review queue.</summary>
public sealed record BadgeProgressDto
{
    public required Guid BadgeProgressKey { get; init; }
    public required Guid MemberKey { get; init; }
    public required Guid KurinKey { get; init; }
    public required string BadgeId { get; init; }
    public required BadgeProgressStatus Status { get; init; }
    public required DateTime? SubmittedAtUtc { get; init; }
    public required DateTime? ReviewedAtUtc { get; init; }
    public required Guid? ReviewedByUserKey { get; init; }
    public required string? ReviewedByName { get; init; }
    public required string? ReviewedByRole { get; init; }
    public required string? ReviewNote { get; init; }
    public required IReadOnlyCollection<BadgeProgressHistoryDto> AuditTrail { get; init; }

    public required string? MemberFirstName { get; init; }
    public required string? MemberLastName { get; init; }
    public required string? MemberPhotoUrl { get; init; }
}

public sealed record BadgeProgressHistoryDto(
    Guid BadgeProgressAuditEventKey,
    BadgeProgressStatus? FromStatus,
    BadgeProgressStatus ToStatus,
    string Action,
    Guid? ActorUserKey,
    string? ActorName,
    string ActorRole,
    DateTime OccurredAtUtc,
    string? Note);

/// <summary>One вмілість, as far as a person has taken it.</summary>
public sealed record BadgeProgressSummaryDto(
    string BadgeId,
    BadgeProgressStatus Status,
    Guid KurinKey,
    DateTime? SubmittedAtUtc,
    DateTime? ReviewedAtUtc);

public sealed record BadgeRequirementDto(string Id, string Text);

public sealed record BadgesMetadataDto(
    string ParserVersion,
    string ToolAuthor,
    string ParserComment,
    DateTimeOffset? ParsedAtUtc,
    string SourceUrl,
    bool FixerEnabled,
    string FixerMode,
    int TotalBadges);

public sealed record MyBadgeDto
{
    public required string BadgeId { get; init; }
    public required string Title { get; init; }
    public required string? ImagePath { get; init; }
    public required BadgeProgressStatus Status { get; init; }
    public required DateTime? SubmittedAtUtc { get; init; }
    public required DateTime? ReviewedAtUtc { get; init; }
}

public sealed record MyBadgesDto
{
    /// <summary>Handed in and waiting for the впорядник.</summary>
    public required IReadOnlyList<MyBadgeDto> OnReview { get; init; }
    /// <summary>Begun and not yet handed in, or sent back.</summary>
    public required IReadOnlyList<MyBadgeDto> InWork { get; init; }
    /// <summary>The latest confirmed, newest first.</summary>
    public required IReadOnlyList<MyBadgeDto> Confirmed { get; init; }
    public required int ConfirmedCount { get; init; }
}

/// <summary>
/// A review is a verdict, and the verdict has to be said. It used to be a plain <c>bool</c>: a body
/// that failed to mention it — a typo in the field name is enough — was read as <c>false</c> and
/// silently **refused** the thing under review. Nullable so that "not said" is its own answer, and
/// the validator turns it into a 400 instead of a rejection nobody asked for.
/// </summary>
public class ReviewBadgeProgressRequest
{
    public bool? IsApproved { get; set; }
    public string? Note { get; set; }
}

public class SubmitBadgeProgressRequest
{
    public string? Note { get; set; }
}

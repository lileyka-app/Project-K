using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Enums.KurinModule;

namespace ProjectK.Common.Dtos.KurinModule;

/// <summary>
/// A провід — a kurin's, its КВ or a гурток's — with everyone who has held its roles.
/// <c>EntityKey</c> is the kurin or the гурток it leads, whichever <c>Type</c> says.
/// </summary>
public sealed record LeadershipDto(
    Guid LeadershipKey,
    LeadershipType Type,
    Guid EntityKey,
    Guid? KurinKey,
    Guid? GroupKey,
    IEnumerable<OfficeMemberDto> LeadershipHistories,
    DateOnly StartDate,
    DateOnly? EndDate);

public class MentorAssignmentDto
{
    public Guid MentorAssignmentKey { get; set; }
    public Guid MentorUserKey { get; set; }
    public Guid GroupKey { get; set; }
    public string GroupName { get; set; } = string.Empty;
    public DateTime AssignedAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public MemberLookupDto? Member { get; set; }
}

public class OfficeMemberDto
{
    public Guid? LeadershipHistoryKey { get; set; }
    public Guid? LeadershipKey { get; set; }
    public string Role { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }

    // Member Details
    public MemberLookupDto Member { get; set; } = null!;
}

/// <summary>One person in a planning session, with how much their absence weighs and when they are busy.</summary>
/// <param name="MemberKey">The member's key as text, as the planning page has always read it.</param>
/// <param name="FullName">Their name as the session lists it.</param>
/// <param name="RoleWeight">How much their absence weighs against the dates.</param>
/// <param name="BusyRanges">When they cannot come.</param>
public sealed record PlanningParticipantDto(
    string MemberKey,
    string FullName,
    double RoleWeight,
    IReadOnlyList<DateRangeDto> BusyRanges);

/// <summary>A camp-date planning session: what was asked, who takes part, and the dates it found.</summary>
/// <param name="PlanningSessionKey">The session.</param>
/// <param name="Name">What the session is called.</param>
/// <param name="KurinKey">The kurin's key as text, as the planning page has always read it.</param>
/// <param name="SearchStart">The first day the camp may start.</param>
/// <param name="SearchEnd">The last day the camp may end.</param>
/// <param name="DurationDays">How long the camp lasts.</param>
/// <param name="IsCalculated">Whether the dates below were found; until then they are empty.</param>
/// <param name="OptimalStartDate">The start the search found best.</param>
/// <param name="OptimalEndDate">The end that start gives.</param>
/// <param name="ConflictScore">How much absence those dates cost; lower is better.</param>
/// <param name="CanDelete">Whether the caller may withdraw this session — its author, or whole-kurin management.</param>
/// <param name="Participants">Who takes part, with when they are busy.</param>
public sealed record PlanningSessionDto(
    Guid PlanningSessionKey,
    string Name,
    string KurinKey,
    DateTime SearchStart,
    DateTime SearchEnd,
    int DurationDays,
    bool IsCalculated,
    DateTime? OptimalStartDate,
    DateTime? OptimalEndDate,
    double ConflictScore,
    bool CanDelete,
    IReadOnlyList<PlanningParticipantDto> Participants);

public class ParticipantRequest
{
    public Guid MemberKey { get; set; }
    public string FullName { get; set; } = string.Empty;
    public double RoleWeight { get; set; }
    public List<DateRangeDto> BusyRanges { get; set; } = [];
}

public class UpsertLeadershipRequest
{
    public string? Type { get; set; }
    public Guid? EntityKey { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public IEnumerable<OfficeMemberDto> LeadershipHistories { get; set; } = [];
}

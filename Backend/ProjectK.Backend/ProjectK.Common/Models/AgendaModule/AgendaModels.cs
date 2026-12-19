using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Enums.IdentityModule;

namespace ProjectK.Common.Models.AgendaModule;

/// <summary>
/// One kurin the person stands in: how the agenda there sees them, the roles their offices there
/// amount to, and the гуртки they lead there.
/// </summary>
public sealed record AgendaKurinViewerModel(
    MembershipDto Membership,
    AgendaViewerContextModel Viewer,
    IReadOnlyList<string> Roles,
    IReadOnlySet<Guid> LedGroupKeys);

/// <summary>
/// Who the current user is on the agenda: their linked member/group, the groups whose items they may
/// see, and whether they manage the whole kurin. Built once per request from the auth claims and the
/// member record.
/// </summary>
public sealed record AgendaViewerContextModel(
    Guid KurinKey,
    Guid? ViewerUserKey,
    Guid? ViewerMemberKey,
    Guid? ViewerOwnGroupKey,
    IReadOnlyCollection<Guid> VisibilityGroupKeys,
    IReadOnlyCollection<Guid> ViewerLeadershipKeys,
    bool CanSeeWholeKurin,
    bool IsLeadership,
    IReadOnlyCollection<Guid>? LedGroupKeysOrNull = null,
    IReadOnlyCollection<Guid>? ViewerTagKeysOrNull = null,
    CapabilityScope TagCarriersReach = CapabilityScope.None)
{
    /// <summary>
    /// Whether the viewer may see that a person in <paramref name="groupKey"/> carries a tag: by the
    /// kurin's «Бачити теги людей», and always for themselves.
    /// </summary>
    public bool SeesTagCarrier(Guid memberKey, Guid? groupKey) =>
        memberKey == ViewerMemberKey
        || TagCarriersReach == CapabilityScope.Kurin
        || (TagCarriersReach == CapabilityScope.OwnGroup && groupKey is { } g && VisibilityGroupKeys.Contains(g));

    /// <summary>The kurin's tags the viewer carries now; whoever gets a tag later sees what was assigned to it.</summary>
    public IReadOnlyCollection<Guid> ViewerTagKeys => ViewerTagKeysOrNull ?? Array.Empty<Guid>();

    /// <summary>The гуртки the viewer runs as провід or впорядник — narrower than what they see, which also holds their own гурток.</summary>
    public IReadOnlyCollection<Guid> LedGroupKeys => LedGroupKeysOrNull ?? Array.Empty<Guid>();

    public AgendaViewerScopeModel ToScope() =>
        new(KurinKey, ViewerUserKey, ViewerMemberKey, VisibilityGroupKeys, ViewerLeadershipKeys, CanSeeWholeKurin, ViewerTagKeys);
}

/// <summary>
/// One task or event as a person sees it from one kurin, read for another module: what it is, whether
/// it is theirs, and — for an event — its occurrences in the window that was asked for.
/// </summary>
/// <param name="IsAddressedToViewer">Aimed at the person, their гурток, провід or tag, or at the whole kurin.</param>
/// <param name="IsByViewer">Raised by the person.</param>
/// <param name="GroupTargetKeys">The гуртки it is aimed at, in the order it names them.</param>
/// <param name="ViewerStatus">A task's state for the person; null for an event, or a task the person has no part in.</param>
/// <param name="CanChangeStatus">Whether the person may move the task on the board.</param>
/// <param name="Occurrences">An event's occurrences in the window, in order; empty for a task.</param>
public sealed record AgendaViewerItemModel(
    Guid AgendaItemKey,
    Guid KurinKey,
    AgendaItemKind Kind,
    string Title,
    string? Description,
    string? Location,
    DateTime? StartUtc,
    DateTime? EndUtc,
    bool IsAllDay,
    bool IsRecurring,
    Guid? AgendaCategoryKey,
    DateTime UpdatedDate,
    bool IsAddressedToViewer,
    bool IsByViewer,
    IReadOnlyList<Guid> GroupTargetKeys,
    bool IsAimedAtKurin,
    AgendaItemStatus? ViewerStatus,
    bool CanChangeStatus,
    IReadOnlyList<AgendaViewerOccurrenceModel> Occurrences);

/// <summary>
/// What one user is allowed to see on the agenda. A member sees items aimed at the kurin, at a group
/// they belong to (<see cref="ViewerGroupKeys"/>, which for a mentor also covers assigned groups) or at
/// themselves (<see cref="ViewerMemberKey"/>), or at a tag they carry now (<see cref="ViewerTagKeys"/>). Leadership that manages the whole kurin sets
/// <see cref="CanSeeWholeKurin"/> and bypasses the assignment filter.
/// </summary>
public sealed record AgendaViewerScopeModel(
    Guid KurinKey,
    Guid? ViewerUserKey,
    Guid? ViewerMemberKey,
    IReadOnlyCollection<Guid> ViewerGroupKeys,
    IReadOnlyCollection<Guid> ViewerLeadershipKeys,
    bool CanSeeWholeKurin,
    IReadOnlyCollection<Guid>? ViewerTagKeys = null);

/// <summary>What a read of a person's dated agenda covers.</summary>
/// <param name="Zone">The kurin's zone, which a series' days are counted in.</param>
/// <param name="Kind">Only tasks or only events; null for both.</param>
/// <param name="IncludeKurinSchedules">Also the kurin's schedule events the person may see but is not addressed by.</param>
/// <param name="WithAnswers">Also the person's answer to every event occurrence.</param>
public sealed record AgendaWindowModel(
    DateTime FromUtc,
    DateTime ToUtc,
    TimeZoneInfo Zone,
    AgendaItemKind? Kind,
    bool IncludeKurinSchedules = false,
    bool WithAnswers = false);

/// <summary>A group of events of the kurin, as other modules name and colour it.</summary>
public sealed record AgendaCategorySummaryModel(
    Guid AgendaCategoryKey,
    Guid KurinKey,
    string Name,
    string ColorHex,
    string? Icon,
    bool RsvpRequired,
    bool IsKurinSchedule,
    int? DefaultDurationMinutes);

/// <summary>What the calendar link answers: a file, or nothing for a token that was never issued.</summary>
public sealed record CalendarFeedFileModel(string Content);

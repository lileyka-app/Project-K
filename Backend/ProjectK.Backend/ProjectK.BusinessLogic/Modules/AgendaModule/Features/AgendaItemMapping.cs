using ProjectK.BusinessLogic.Modules.AgendaModule.Rules;
using ProjectK.BusinessLogic.Modules.AgendaModule.Services;
using ProjectK.Common.Dtos.AgendaModule;
using ProjectK.Common.Entities.AgendaModule;
using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Models.AgendaModule;
using ProjectK.Common.Rules.AgendaModule;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Features;

/// <summary>
/// Builds <see cref="AgendaItemDto"/> from an entity plus name lookups and the viewer context.
/// Kept in one place so the calendar and board return identical shapes and per-viewer flags.
/// </summary>
internal static class AgendaItemMapping
{
    public static AgendaItemDto Create(
        AgendaItem item,
        AgendaViewerContextModel viewer,
        string kurinLabel,
        IReadOnlyDictionary<Guid, string> groupNames,
        IReadOnlyDictionary<Guid, string> memberNames,
        IReadOnlyDictionary<Guid, string> creatorNames,
        IReadOnlyDictionary<Guid, string> targetLabels,
        IReadOnlyDictionary<Guid, AgendaCategory> categories,
        AgendaRosterModel roster,
        DateTime? occurrenceStartUtc = null,
        DateTime? occurrenceEndUtc = null)
    {
        AgendaCategory? category = null;
        if (item.AgendaCategoryKey.HasValue)
        {
            categories.TryGetValue(item.AgendaCategoryKey.Value, out category);
        }

        var scope = viewer.ToScope();
        var onSchedule = category?.IsKurinSchedule == true;
        var raisedByViewer = viewer.ViewerUserKey.HasValue && item.CreatedByUserKey == viewer.ViewerUserKey.Value;
        var addressed = AgendaVisibilityRules.IsAddressedTo(item, scope);

        // For a recurring series the calendar shows one row per occurrence: the dates come from the
        // expansion, but the key stays the series key so edit/delete act on the whole series (v1).
        var isInstance = occurrenceStartUtc.HasValue;

        return new AgendaItemDto
        {
            AgendaItemKey = item.AgendaItemKey,
            KurinKey = item.KurinKey,
            Kind = item.Kind,
            Title = item.Title,
            Description = item.Description,
            Location = item.Location,
            Status = AgendaCompletionRules.ItemStatus(item, roster),
            ViewerStatus = AgendaCompletionRules.ViewerStatus(item, viewer, roster),
            // Stamp Kind=Utc so the JSON carries a 'Z'; EF returns these as Unspecified, which would
            // otherwise serialize without an offset and be read as local time by the browser.
            StartUtc = AsUtc(occurrenceStartUtc ?? item.StartUtc),
            EndUtc = AsUtc(isInstance ? occurrenceEndUtc : item.EndUtc),
            IsAllDay = item.IsAllDay,
            CreatedByUserKey = item.CreatedByUserKey,
            CreatedByName = creatorNames.TryGetValue(item.CreatedByUserKey, out var creator) ? creator : null,
            CreatedUtc = DateTime.SpecifyKind(item.CreatedDate, DateTimeKind.Utc),
            UpdatedUtc = DateTime.SpecifyKind(item.UpdatedDate, DateTimeKind.Utc),
            CompletedAtUtc = AsUtc(item.CompletedAtUtc),
            ArchivedAtUtc = AsUtc(item.ArchivedAtUtc),
            ArchivedByName = NameOf(item.ArchivedByUserKey, creatorNames),
            CanEdit = AgendaPermissionService.CanManage(item, viewer),
            CanChangeStatus = AgendaCompletionRules.CanChangeStatus(item, viewer),
            AddressedToViewer = addressed,
            IsKurinSchedule = onSchedule,
            Audience = onSchedule && !addressed && !raisedByViewer ? AgendaAudience.Schedule : AgendaAudience.Assigned,
            CategoryKey = category?.AgendaCategoryKey,
            CategoryName = category?.Name,
            CategoryColorHex = category?.ColorHex,
            CategoryIcon = category?.Icon,
            RecurrenceFrequency = item.RecurrenceFrequency,
            RecurrenceInterval = item.RecurrenceInterval,
            RecurrenceByWeekday = item.RecurrenceByWeekday,
            RecurrenceEndUtc = AsUtc(item.RecurrenceEndUtc),
            RecurrenceCount = item.RecurrenceCount,
            IsRecurrenceInstance = isInstance,
            SeriesStartUtc = AsUtc(item.StartUtc),
            SeriesEndUtc = AsUtc(item.EndUtc),
            Assignments = item.Assignments
                .Select(a => ToDto(item, a, viewer, roster, kurinLabel, groupNames, memberNames, creatorNames, targetLabels))
                .ToList()
        };
    }

    private static AgendaAssignmentDto ToDto(
        AgendaItem item,
        AgendaAssignment assignment,
        AgendaViewerContextModel viewer,
        AgendaRosterModel roster,
        string kurinLabel,
        IReadOnlyDictionary<Guid, string> groupNames,
        IReadOnlyDictionary<Guid, string> memberNames,
        IReadOnlyDictionary<Guid, string> userNames,
        IReadOnlyDictionary<Guid, string> targetLabels)
    {
        var mode = AgendaCompletionRules.ModeOf(assignment);
        var dto = new AgendaAssignmentDto
        {
            AgendaAssignmentKey = assignment.AgendaAssignmentKey,
            TargetType = assignment.TargetType,
            TargetKey = assignment.TargetKey,
            Label = ResolveLabel(assignment, kurinLabel, groupNames, memberNames, targetLabels),
            CompletionMode = mode,
            Status = AgendaCompletionRules.TargetStatus(assignment, roster),
            StatusChangedByName = NameOf(assignment.StatusChangedByUserKey, userNames),
            StatusChangedAtUtc = AsUtc(assignment.StatusChangedAtUtc),
            CanChangeStatus = AgendaCompletionRules.CanMoveTarget(item, assignment, viewer),
            DoneCount = null,
            PeopleCount = null,
            Parts = null
        };

        if (mode != AgendaCompletionMode.PerMember)
        {
            return dto;
        }

        // Who carries a tag is shown only as far as the viewer may see tags; the target's own state is not.
        var people = assignment.TargetType == AgendaTargetType.Tag
            ? roster.MembersIn(assignment).Where(person => viewer.SeesTagCarrier(person, roster.GroupOf(person))).ToList()
            : roster.MembersIn(assignment);
        var parts = AgendaCompletionRules.PartsByMember(assignment);
        dto.PeopleCount = people.Count;
        dto.DoneCount = people.Count(person => parts.TryGetValue(person, out var part) && part.Status == AgendaItemStatus.Done);

        if (AgendaCompletionRules.Runs(item, assignment, viewer))
        {
            dto.Parts = people
                .Select(person =>
                {
                    parts.TryGetValue(person, out var part);
                    return new AgendaPartDto
                    {
                        MemberKey = person,
                        Name = memberNames.TryGetValue(person, out var name) ? name : "—",
                        Status = part?.Status ?? AgendaItemStatus.Todo,
                        ChangedByName = part is null ? null : NameOf(part.ChangedByUserKey, userNames),
                        ChangedAtUtc = part is null ? null : AsUtc(part.ChangedAtUtc),
                        CanChangeStatus = AgendaCompletionRules.CanMovePart(item, assignment, viewer, person)
                    };
                })
                .OrderBy(p => p.Status == AgendaItemStatus.Done)
                .ThenBy(p => p.Name)
                .ToList();
        }

        return dto;
    }

    private static string? NameOf(Guid? userKey, IReadOnlyDictionary<Guid, string> userNames) =>
        userKey is { } key && userNames.TryGetValue(key, out var name) ? name : null;

    /// <summary>Marks a stored-UTC value as <see cref="DateTimeKind.Utc"/> so JSON emits a trailing 'Z'.</summary>
    private static DateTime? AsUtc(DateTime? value) =>
        value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : null;

    private static string ResolveLabel(
        AgendaAssignment assignment,
        string kurinLabel,
        IReadOnlyDictionary<Guid, string> groupNames,
        IReadOnlyDictionary<Guid, string> memberNames,
        IReadOnlyDictionary<Guid, string> targetLabels)
    {
        return assignment.TargetType switch
        {
            AgendaTargetType.Kurin => kurinLabel,
            AgendaTargetType.Group => groupNames.TryGetValue(assignment.TargetKey, out var name) ? name : "—",
            AgendaTargetType.Member => memberNames.TryGetValue(assignment.TargetKey, out var name) ? name : "—",
            AgendaTargetType.Leadership => targetLabels.TryGetValue(assignment.TargetKey, out var name) ? name : "—",
            AgendaTargetType.Tag => targetLabels.TryGetValue(assignment.TargetKey, out var name) ? name : AgendaNameRules.TagLabel(null),
            _ => "—"
        };
    }
}

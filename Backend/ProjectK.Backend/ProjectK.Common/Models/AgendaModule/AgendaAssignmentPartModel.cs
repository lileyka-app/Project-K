using ProjectK.Common.Entities.AgendaModule;

namespace ProjectK.Common.Models.AgendaModule;

/// <summary>The part of a task that is the viewer's own: a whole target, or their row in one done «кожному окремо».</summary>
public sealed record AgendaAssignmentPartModel(AgendaAssignment Assignment, Guid? MemberKey);

using ProjectK.Common.Enums.AgendaModule;

namespace ProjectK.Common.Dtos.AgendaModule.Requests;

/// <summary>Body for a dashboard RSVP; <c>OccurrenceStartUtc</c> names the occurrence of a series, null for a one-off event.</summary>
public sealed record SetMyEventResponseRequest(AgendaResponseStatus? Status, DateTime? OccurrenceStartUtc = null);

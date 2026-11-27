using System.Text.Json.Serialization;
using ProjectK.Common.Enums.AgendaModule;

namespace ProjectK.Common.Dtos.AgendaModule;

/// <summary>One person's answer, with display name and — for «Going» — whether capacity pushed them to the waitlist.</summary>
public sealed record AgendaResponseDto
{
    public required Guid UserKey { get; init; }
    public required string DisplayName { get; init; }
    public required AgendaResponseStatus Status { get; init; }
    public required DateTime RespondedAtUtc { get; init; }

    /// <summary>True for a «Going» answer beyond the category capacity; always false for NotGoing/Maybe.</summary>
    public required bool IsWaitlisted { get; init; }
}

/// <summary>The full RSVP picture for one occurrence of an event: everyone's answer, the counts, and the caller's own choice.</summary>
public sealed record AgendaResponsesDto
{
    public required Guid AgendaItemKey { get; init; }

    /// <summary>The occurrence the picture is of; null for a one-off event.</summary>
    public required DateTime? OccurrenceStartUtc { get; init; }
    public required int? Capacity { get; init; }
    public required bool WaitlistEnabled { get; init; }
    public required AgendaResponseStatus? MyStatus { get; init; }
    public required int GoingConfirmedCount { get; init; }
    public required int GoingWaitlistCount { get; init; }
    public required int NotGoingCount { get; init; }
    public required int MaybeCount { get; init; }
    public required List<AgendaResponseDto> Responses { get; init; }
}

/// <summary>Body for an RSVP set; <c>OccurrenceStartUtc</c> names the occurrence of a series, null for a one-off event.</summary>
public sealed record SetAgendaResponseRequest([property: JsonRequired] AgendaResponseStatus Status, DateTime? OccurrenceStartUtc = null);

/// <summary>Body for a dashboard RSVP; <c>OccurrenceStartUtc</c> names the occurrence of a series, null for a one-off event.</summary>
public sealed record SetMyEventResponseRequest(AgendaResponseStatus? Status, DateTime? OccurrenceStartUtc = null);

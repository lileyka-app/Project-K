namespace ProjectK.Common.Models.AgendaModule;

/// <summary>What the calendar link answers: a file, or nothing for a token that was never issued.</summary>
public sealed record CalendarFeedFileModel(string Content);

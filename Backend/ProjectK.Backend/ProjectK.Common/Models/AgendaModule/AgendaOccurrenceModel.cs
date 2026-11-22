namespace ProjectK.Common.Models.AgendaModule;

/// <summary>One materialised occurrence of a (possibly recurring) item.</summary>
public readonly record struct AgendaOccurrenceModel(DateTime StartUtc, DateTime? EndUtc);

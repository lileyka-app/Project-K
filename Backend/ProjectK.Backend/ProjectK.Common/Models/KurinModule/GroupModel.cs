namespace ProjectK.Common.Models.KurinModule;

/// <summary>A гурток by name, with the kurin it is in.</summary>
public sealed record GroupModel(Guid GroupKey, Guid KurinKey, string Name);

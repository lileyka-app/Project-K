namespace ProjectK.Common.Dtos.KraiModule.Requests;

/// <summary>A new revision: <see cref="BaseRevision"/> is the one the editor started from.</summary>
public sealed record SaveKraiProfileRequest(int BaseRevision, KraiProfileDocumentDto Document, string? Note);

namespace ProjectK.Common.Dtos.KraiModule;

/// <summary>
/// A край's profile as it is stored: one JSON document per revision. Every value is optional; a
/// value left out is taken from code, so an older document still reads after Lilejka grows a new
/// setting. Adding a setting means a nullable field here, its default in
/// <c>KraiProfileDirectory</c> and its place in <see cref="KraiProfileDto"/>.
/// </summary>
public sealed record KraiProfileDocumentDto
{
    public const int CurrentSchemaVersion = 1;

    public KraiCatalogDocumentDto? Catalog { get; init; }
    public KraiLocaleDocumentDto? Locale { get; init; }
    public KraiCardFieldsDocumentDto? CardFields { get; init; }
    public KraiDuesDocumentDto? Dues { get; init; }
}

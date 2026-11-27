namespace ProjectK.Common.Dtos.KurinModule;

/// <summary>
/// The file as the mapping screen needs it: the columns to map, and every data row, so the
/// import can be planned and applied without uploading the file a second time.
/// <paramref name="Shape"/> is what this kurin's import asks for.
/// </summary>
public sealed record RosterImportPreviewDto(
    IReadOnlyList<RosterImportColumnDto> Columns,
    IReadOnlyList<SheetRowDto> Rows,
    RosterImportFieldsDto Shape);

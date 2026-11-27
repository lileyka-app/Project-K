using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.Shared;

namespace ProjectK.Common.Dtos.KurinModule;

/// <summary>
/// One column of the file, and what the провід said it means. <paramref name="Level"/> is set
/// only for <see cref="RosterField.LevelDate"/>.
/// </summary>
public sealed record RosterColumnMappingDto(int Index, RosterField Field, PlastLevel? Level = null);

/// <summary>One column of the file: its heading, an example of what is in it, and our guess.</summary>
public sealed record RosterImportColumnDto(
    int Index,
    string Header,
    string? Sample,
    RosterField SuggestedField,
    PlastLevel? SuggestedLevel);

/// <summary>One row's verdict, with the row number the person sees in Excel.</summary>
/// <param name="AccountInvited">
/// Whether an account was opened for the person and an activation letter sent to the row's
/// address (on a dry run: whether one would be).
/// </param>
public sealed record RosterImportEntryDto(
    int RowNumber,
    string Name,
    RosterImportOutcome Outcome,
    string? Reason = null,
    bool AccountInvited = false);

/// <summary>
/// What the mapping screen offers one kurin: the fields a row cannot go without, the ones it may
/// carry, the ступені a date column can be, and whether rows go into гуртки at all. Sent with the
/// preview, so the screen asks exactly what the import will check.
/// </summary>
public sealed record RosterImportFieldsDto(
    IReadOnlyList<RosterField> Required,
    IReadOnlyList<RosterField> Optional,
    IReadOnlyList<PlastLevel> LevelDates,
    bool PlacesInGroups);

/// <summary>
/// The file as the mapping screen needs it: the columns to map, and every data row, so the
/// import can be planned and applied without uploading the file a second time.
/// <paramref name="Shape"/> is what this kurin's import asks for.
/// </summary>
public sealed record RosterImportPreviewDto(
    IReadOnlyList<RosterImportColumnDto> Columns,
    IReadOnlyList<SheetItemDto> Rows,
    RosterImportFieldsDto Shape);

/// <summary>
/// The whole picture before or after writing: what happens to each row, which гуртки would have
/// to be opened, and which rows name a different kurin than the one being imported into.
/// </summary>
public sealed record RosterImportReportDto(
    IReadOnlyList<RosterImportEntryDto> Rows,
    IReadOnlyList<string> MissingGroups,
    IReadOnlyList<int> ForeignKurinRows,
    bool DryRun)
{
    public int CreatedCount => Rows.Count(row => row.Outcome == RosterImportOutcome.Created);

    public int AttachedCount => Rows.Count(row => row.Outcome == RosterImportOutcome.Attached);

    public int AlreadyHereCount => Rows.Count(row => row.Outcome == RosterImportOutcome.AlreadyHere);

    public int RejectedCount => Rows.Count(row => row.Outcome == RosterImportOutcome.Rejected);

    public int InvitedCount => Rows.Count(row => row.AccountInvited);
}

/// <summary>One row as it was read, with the number the person sees in Excel.</summary>
public sealed record SheetItemDto(int Number, IReadOnlyList<string> Cells);

/// <summary>
/// Which registry columns to write, in the order they are shown. Sent in a body rather than a
/// query string only because the list is long; nothing here is personal.
/// </summary>
public sealed class ExportRegistryRequest
{
    public IReadOnlyList<string>? Columns { get; set; }
}

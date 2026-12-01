namespace ProjectK.Common.Models.KurinModule;

/// <summary>The file and the name to offer it under.</summary>
public sealed record RegistryFileModel(byte[] Content, string FileName);

/// <summary>
/// One cell. A date is kept as a date and a count as a number, so the spreadsheet sorts, formats and
/// sums them as what they are instead of as text that merely looks like them.
/// </summary>
public readonly record struct SheetCellModel(string? Text, DateOnly? Date, int? Number)
{
    public static SheetCellModel Of(string? text) => new(text, null, null);

    public static SheetCellModel Of(DateOnly? date) => new(null, date, null);

    public static SheetCellModel Count(int number) => new(null, null, number);
}

/// <summary>One sheet: what it is called, its header row, and the rows under it.</summary>
public sealed record SheetTableModel(
    string Name,
    IReadOnlyList<string> Headers,
    IReadOnlyList<IReadOnlyList<SheetCellModel>> Rows);

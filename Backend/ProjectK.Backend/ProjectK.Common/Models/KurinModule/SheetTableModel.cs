namespace ProjectK.Common.Models.KurinModule;

/// <summary>One sheet: what it is called, its header row, and the rows under it.</summary>
public sealed record SheetTableModel(
    string Name,
    IReadOnlyList<string> Headers,
    IReadOnlyList<IReadOnlyList<SheetCellModel>> Rows);

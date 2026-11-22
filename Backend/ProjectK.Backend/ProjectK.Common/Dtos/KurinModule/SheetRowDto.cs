namespace ProjectK.Common.Dtos.KurinModule;

/// <summary>One row as it was read, with the number the person sees in Excel.</summary>
public sealed record SheetRowDto(int Number, IReadOnlyList<string> Cells);

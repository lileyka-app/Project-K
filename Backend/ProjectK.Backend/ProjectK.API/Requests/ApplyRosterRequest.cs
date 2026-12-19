using ProjectK.BusinessLogic.Modules.KurinModule.Features.Import;
using ProjectK.Common.Dtos.KurinModule;

namespace ProjectK.API.Requests;

/// <summary>
/// A roster the провід has finished mapping. The rows come back from the preview rather than from
/// a second upload, so what is confirmed is exactly what was shown on screen.
/// </summary>
public class ApplyRosterRequest
{
    public IReadOnlyList<SheetRowDto> Rows { get; set; } = [];

    public IReadOnlyList<RosterColumnMappingDto> Mapping { get; set; } = [];

    /// <summary>Open the гуртки the file names and the kurin does not have.</summary>
    public bool? CreateMissingGroups { get; set; }

    /// <summary>Report what would happen without writing anything.</summary>
    public bool? DryRun { get; set; }
}

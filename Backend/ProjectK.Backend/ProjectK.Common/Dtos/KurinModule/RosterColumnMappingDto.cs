using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.Shared;

namespace ProjectK.Common.Dtos.KurinModule;

/// <summary>
/// One column of the file, and what the провід said it means. <paramref name="Level"/> is set
/// only for <see cref="RosterField.LevelDate"/>.
/// </summary>
public sealed record RosterColumnMappingDto(int Index, RosterField Field, PlastLevel? Level = null);

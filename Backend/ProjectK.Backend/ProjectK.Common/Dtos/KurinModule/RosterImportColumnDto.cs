using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.Shared;

namespace ProjectK.Common.Dtos.KurinModule;

/// <summary>One column of the file: its heading, an example of what is in it, and our guess.</summary>
public sealed record RosterImportColumnDto(
    int Index,
    string Header,
    string? Sample,
    RosterField SuggestedField,
    PlastLevel? SuggestedLevel);

using ProjectK.Common.Enums.KurinModule;

namespace ProjectK.Common.Dtos.KurinModule;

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

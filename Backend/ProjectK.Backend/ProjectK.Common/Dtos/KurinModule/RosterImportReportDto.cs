using ProjectK.Common.Enums.KurinModule;

namespace ProjectK.Common.Dtos.KurinModule;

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

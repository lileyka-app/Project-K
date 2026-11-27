namespace ProjectK.BusinessLogic.Modules.ScoreModule.Rules;

/// <summary>
/// The words a score trail event is stored with: what changed (<c>Subject</c>) and how
/// (<c>Action</c>). Saved in the database as they are, so a value never changes.
/// </summary>
internal static class ScoreHistoryRules
{
    public const string Created = "Created";
    public const string Updated = "Updated";
    public const string Deleted = "Deleted";

    public const string Attendance = "Attendance";
    public const string Entry = "Entry";
    public const string Rule = "Rule";
    public const string AttendanceRate = "AttendanceRate";
    public const string Item = "Item";
    public const string Stage = "Stage";
    public const string Settings = "Settings";
    public const string PrivateEntry = "PrivateEntry";
    public const string PrivateCriterion = "PrivateCriterion";
}

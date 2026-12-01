using System.Text.Json.Serialization;

namespace ProjectK.Common.Enums.ProbesAndBadgesModule;

public enum ProbeProgressStatus
{
    NotStarted,
    InProgress,
    Completed,
    Verified
}

/// <summary>Whether a probe nobody has started for a person yet may be started now.</summary>
public enum ProbeStart
{
    Allowed,

    /// <summary>The probe is not one this person walks: another edition, or not in the catalogue.</summary>
    NotInSequence,

    /// <summary>The probe before it in the sequence is not closed yet.</summary>
    WaitsForPrevious
}

public enum BadgeProgressStatus
{
    Draft,
    Submitted,
    Confirmed,
    Rejected
}

/// <summary>Whether a catalogue picture is of a ступінь or of a відзначення.</summary>
public enum CatalogAwardKind
{
    /// <summary>A ступінь; the clients still read it by its old name.</summary>
    [JsonStringEnumMemberName("Degree")]
    PlastLevel,
    Award
}

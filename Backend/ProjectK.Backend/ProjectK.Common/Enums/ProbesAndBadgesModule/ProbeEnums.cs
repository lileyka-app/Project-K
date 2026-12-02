using System.Text.Json.Serialization;

namespace ProjectK.Common.Enums.ProbesAndBadgesModule;

public enum ProbeProgressStatus
{
    NotStarted,
    InProgress,
    Completed,
    Verified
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

namespace ProjectK.Common.Enums.ProbesAndBadgesModule;

/// <summary>Whether a probe nobody has started for a person yet may be started now.</summary>
public enum ProbeStart
{
    Allowed,

    /// <summary>The probe is not one this person walks: another edition, or not in the catalogue.</summary>
    NotInSequence,

    /// <summary>The probe before it in the sequence is not closed yet.</summary>
    WaitsForPrevious
}

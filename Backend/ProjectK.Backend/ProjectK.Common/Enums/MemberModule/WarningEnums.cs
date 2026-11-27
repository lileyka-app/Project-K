using System.Text.Json.Serialization;

namespace ProjectK.Common.Enums.MemberModule;

// Values start at 1 by design: there is no meaningful "no warning" level, and the unset
// default (0) is an invalid state, rejected by Enum.IsDefined in AssignMemberWarningCommand.
// Do not add None = 0 — it would let an unset Level slip past that guard.
public enum MemberWarningLevel
{
    Level1 = 1,
    Level2 = 2,
    Level3 = 3
}

/// <summary>Whose перестороги someone may cancel.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<WarningCancelAbility>))]
public enum WarningCancelAbility
{
    /// <summary>None at all.</summary>
    None,

    /// <summary>Only those they gave themselves, of a level they may still give.</summary>
    OwnIssued,

    /// <summary>Anyone's.</summary>
    Any
}

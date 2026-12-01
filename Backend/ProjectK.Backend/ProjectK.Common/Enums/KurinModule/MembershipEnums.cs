using System.Text.Json.Serialization;

namespace ProjectK.Common.Enums.KurinModule;

/// <summary>
/// What a person is in a kurin. A юнак and the виховник who runs their гурток are both members of
/// it, but only one of them is passing проби there — and the same person can be Youth in one kurin
/// and Staff in another.
/// </summary>
public enum MembershipKind
{
    /// <summary>A member of the kurin in the ordinary sense: юнак, старший пластун, сеньйор.</summary>
    Youth = 0,

    /// <summary>Part of the kurin's виховний склад without being a member of its youth body.</summary>
    Staff = 1
}

/// <summary>What a kurin asks of the kurin a person stands in. Stored as a number — the values are frozen.</summary>
public enum MembershipTransferKind
{
    /// <summary>
    /// «Перевести»: the membership in the person's kurin closes, and one in the asking kurin opens. The
    /// clients still read it by its old name.
    /// </summary>
    [JsonStringEnumMemberName("Transfer")]
    Move = 0,

    /// <summary>«Прийняти ще й до нас»: the person keeps their kurin and stands in the asking one too.</summary>
    AlsoJoin = 1,
}

/// <summary>
/// Where a request between kurins stands. Stored as a number — the values are frozen. A request
/// still pending after its <c>ExpiresAtUtc</c> has expired; that is read from the date, not stored.
/// </summary>
public enum MembershipTransferStatus
{
    Pending = 0,
    Approved = 1,
    Declined = 2,
    Cancelled = 3,
}

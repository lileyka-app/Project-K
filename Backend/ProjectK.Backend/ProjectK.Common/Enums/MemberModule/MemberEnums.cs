namespace ProjectK.Common.Enums.MemberModule;

/// <summary>A group of a person's data that a kurin shows or hides as one.</summary>
public enum MemberDataGroup
{
    Contacts,
    BirthDate,
    Birthday,
    Address,
    Parents,
    Extras
}

/// <summary>
/// The вишколи the life story knows by name, shown by their acronyms only. Anything else is <see cref="Other"/>, named by the person.
/// The numbers are stored, so a new course takes a new number and none is ever reused.
/// </summary>
public enum TrainingCourse
{
    /// <summary>КВДЧ — кваліфікаційний вишкіл дійсного членства.</summary>
    Kvdch = 1,

    /// <summary>КВВ — крайовий вишкіл виховників.</summary>
    Kvv = 2,

    /// <summary>РОВ — Рада орлиного вогню, вишкіл новацьких виховників.</summary>
    Rov = 3,

    /// <summary>КВЗ — крайовий вишкіл звʼязкових.</summary>
    Kvz = 4,

    /// <summary>ЛШ — Лісова школа.</summary>
    LisovaShkola = 5,

    /// <summary>ШБ — Школа булавних.</summary>
    ShkolaBulavnykh = 6,

    Other = 99
}

/// <summary>
/// What a shared member card may show besides the name. Stored as flags. Contacts, address, date of
/// birth, school, parents and the вкладка are not here on purpose: no card ever shows them.
/// Sent as a number (each property says so): the API writes other enums by name, and a
/// name list like «Kurin, Level» is no way to hand flags to a client.
/// </summary>
[Flags]
public enum CardField
{
    None = 0,
    Photo = 1,

    /// <summary>The kurins the person stands in, with the гурток.</summary>
    Kurin = 2,

    /// <summary>The ступінь.</summary>
    Level = 4,

    /// <summary>Confirmed відзначення.</summary>
    Awards = 8,

    /// <summary>Confirmed вмілості.</summary>
    Badges = 16,

    /// <summary>Verified проби.</summary>
    Probes = 32,

    /// <summary>
    /// With <see cref="Awards"/>: відзначення from the whole Plast way — УПЮ, УСП, УПС — rather than
    /// only the line the person stands in now.
    /// </summary>
    AwardsHistory = 64,

    All = Photo | Kurin | Level | Awards | Badges | Probes | AwardsHistory
}

/// <summary>What a line the person adds to their life story is about.</summary>
public enum LifeEntryKind
{
    /// <summary>A вишкіл: a named course, its number and its комендант.</summary>
    Training = 1,

    /// <summary>A табір.</summary>
    Camp = 2,

    /// <summary>Any other захід: a мандрівка, a зустріч, an акція.</summary>
    Event = 3
}

// Values start at 1 by design: there is no meaningful "no award" level, so the unset
// default (0) is an invalid state rather than a valid member. Do not add None = 0.
public enum MemberAwardLevel
{
    First = 1,
    Second = 2,
    Third = 3,
    Fourth = 4
}

public enum MemberProfileVerificationStatus
{
    Unverified = 0,
    VerifiedStale = 1,
    VerifiedCurrent = 2
}

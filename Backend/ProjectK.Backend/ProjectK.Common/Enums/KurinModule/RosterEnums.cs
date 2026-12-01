using ProjectK.Common.Enums.Shared;

namespace ProjectK.Common.Enums.KurinModule;

/// <summary>
/// What a column of someone's roster can mean. The names are the wire contract with the mapping
/// screen; the Ukrainian ones are only labels and headings to guess from.
/// </summary>
public enum RosterField
{
    Ignore = 0,
    LastName,
    FirstName,
    MiddleName,
    DateOfBirth,

    /// <summary>The ступінь as a word — «скоб», «пл. розв.», «учасник».</summary>
    PlastLevel,

    /// <summary>The day that ступінь was reached. Required with it: see IMPORT-01.</summary>
    PlastLevelDate,

    GroupName,
    KurinNumber,
    PhoneNumber,
    Email,
    Address,
    School,

    /// <summary>A column holding the date of one named ступінь. Carries which one.</summary>
    LevelDate
}

/// <summary>What the import would do, or did, with one row.</summary>
public enum RosterImportOutcome
{
    /// <summary>A person the system has never seen. A member record is opened.</summary>
    Created,

    /// <summary>Someone already here. They are taken into the kurin, not duplicated.</summary>
    Attached,

    /// <summary>Already in this kurin. Nothing to do, and not an error.</summary>
    AlreadyHere,

    Rejected
}

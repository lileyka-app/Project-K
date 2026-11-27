namespace ProjectK.Common.Enums.KurinModule;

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

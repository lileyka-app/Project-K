namespace ProjectK.BusinessLogic.Modules.JournalModule;

/// <summary>The codes a journal request fails with; the client picks its wording by them.</summary>
internal static class JournalErrors
{
    /// <summary>The journal asked for is not the kurin the session acts in.</summary>
    public const string JournalOutsideKurin = "JournalOutsideKurin";

    /// <summary>The kurin's policy gives the caller no reach into the journal.</summary>
    public const string JournalReadNotAllowed = "JournalReadNotAllowed";

    public const string Unauthorized = "Unauthorized";
}

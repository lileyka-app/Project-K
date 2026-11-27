using System.Text.RegularExpressions;

namespace ProjectK.Architecture.Tests;

/// <summary>
/// ARCH level 4: one concept, one word, and the word in code is the word in the interface. Five words
/// had grown for a membership transfer and two for a scope; each made a reader ask whether two names
/// meant two things. A type name may not carry a word the glossary retired, nor one of the role-like
/// words that hid what a class is (<c>Reader</c>, <c>Book</c>, <c>Summary</c>…).
/// </summary>
public partial class GlossaryRules
{
    private const string Glossary = "ARCHITECTURE.md › «Словник»; CONTRIBUTING.md › Бекенд › «Словник імен»";

    /// <summary>Words no type name carries: the role-like ones from CONTRIBUTING, then the glossary's old names.</summary>
    private static readonly string[] RetiredWords =
    [
        "Reader", "Writer", "Store", "Directory", "Resolver", "Factory", "Provider", "Access", "Trail", "Names",
        "Record", "Row", "Summary", "Snapshot", "Document", "Book", "Ledger", "Box", "Line", "Shape", "Lens",
        "Reach", "Route", "Routing", "Moves", "Holds", "Hold", "Stake", "View", "Source", "Person", "People", "Actor",
        "Branch", "Stint", "Ask", "Offer", "Audit", "Degree", "Honour", "Honours", "Rsvp", "Accrual",
    ];

    /// <summary>Old names of two words or more, each one concept the glossary now calls otherwise.</summary>
    private static readonly string[] RetiredPhrases =
    [
        "LeadershipHistory", "LeadershipRole", "MemberOffice", "PrivateScore", "MembershipRequest", "UserRefreshToken",
    ];

    /// <summary>Framework endings that happen to contain a retired word, and the glossary's own exceptions.</summary>
    private static readonly string[] Kept = ["ControllerFeatureProvider", "DbContextFactory", "ProbeProjectReach", "KvBook", "CashBox"];

    [GeneratedRegex("[A-Z][a-z0-9]*|[A-Z]+(?![a-z])")]
    private static partial Regex Word();

    [Fact]
    public void EveryType_ShouldUseTheGlossary()
    {
        var offenders = RoleRules.WrittenTypes()
            .Where(type => Retires(RoleRules.Name(type)))
            .Select(SourceTree.SourceName)
            .Distinct();

        Baseline.HoldFile(
            offenders,
            "GlossaryWords",
            $"Types named with a word the glossary retired; take the word the glossary gives the concept ({Glossary}):");
    }

    private static bool Retires(string name)
    {
        var bare = Kept.Aggregate(name, (current, kept) => current.Replace(kept, string.Empty, StringComparison.Ordinal));
        var words = Word().Matches(bare).Select(match => match.Value).ToList();
        return words.Any(word => RetiredWords.Contains(word, StringComparer.Ordinal))
            || (words.Count > 1 && words[^1] == "Settings")
            || (bare.Contains("Invitation", StringComparison.Ordinal) && !bare.Contains("AccountInvitation", StringComparison.Ordinal))
            || RetiredPhrases.Any(phrase => bare.Contains(phrase, StringComparison.Ordinal));
    }
}

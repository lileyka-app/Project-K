using FluentAssertions;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Entities.JournalModule;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace ProjectK.Architecture.Tests;

/// <summary>
/// The kurin's journal is written in one way and read in few. A handler records through
/// <c>IJournalModule</c>, which stamps the actor and strips private data; reaching the writer or the
/// table directly would skip both. Reading is the audit module's query, and the проби and вмілості,
/// whose status history the journal holds — through <see cref="IKurinJournalRepository"/> only.
/// Empty, and it stays empty.
/// </summary>
public class JournalBoundaryRules
{
    private const string JournalModule = @"ProjectK\.BusinessLogic\.Modules\.JournalModule(\..*)?";
    private const string ProbesAndBadgesModule = @"ProjectK\.BusinessLogic\.Modules\.ProbesAndBadgesModule(\..*)?";

    [Fact]
    public void JournalWriter_ShouldBeReachedOnlyFromTheJournalModule()
    {
        var rule = Types()
            .That().ResideInNamespaceMatching(@"ProjectK\.(BusinessLogic|API)\..*")
            .And().DoNotResideInNamespaceMatching(JournalModule)
            .Should().NotDependOnAny(typeof(IKurinJournalEntryRepository));

        ProjectKArchitecture.Violations(rule).Should().BeEmpty(
            "every journal entry goes through IJournalModule");
    }

    [Fact]
    public void JournalData_ShouldBeReadOnlyByTheJournalModuleAndTheProgressTrails()
    {
        var rule = Types()
            .That().ResideInNamespaceMatching(@"ProjectK\.(BusinessLogic|API)\..*")
            .And().DoNotResideInNamespaceMatching(JournalModule)
            .And().DoNotResideInNamespaceMatching(ProbesAndBadgesModule)
            .Should().NotDependOnAny(
                typeof(KurinJournalEntry),
                typeof(IKurinJournalRepository));

        ProjectKArchitecture.Violations(rule).Should().BeEmpty(
            "the journal is read through the audit module's query, or by the проби and вмілості for their own trail");
    }
}

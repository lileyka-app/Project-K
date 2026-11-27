using FluentAssertions;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Dtos.JournalModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Rules.JournalModule;

namespace ProjectK.BusinessLogic.Tests.KurinModule;

/// <summary>Entering, refusing and ending the danger zone write one shape of journal entry.</summary>
public class ArchiveDangerZoneJournalTests
{
    [Fact]
    public void JournalEntry_IsAboutTheAccount_InTheKurin_WithOneDetail()
    {
        var userKey = Guid.NewGuid();
        var kurinKey = Guid.NewGuid();

        var entry = ArchiveDangerZoneService.JournalEntry(JournalActionRules.Archive.DangerZoneEnded, userKey, kurinKey, "reason", "spent");

        entry.Area.Should().Be(JournalArea.Archive);
        entry.Action.Should().Be(JournalActionRules.Archive.DangerZoneEnded);
        entry.SubjectKey.Should().Be(userKey);
        entry.SubjectLabel.Should().Be("Небезпечний режим");
        entry.SubjectMemberKey.Should().BeNull();
        entry.Note.Should().BeNull();
        entry.KurinKey.Should().Be(kurinKey);
        entry.Changes.Should().BeEquivalentTo([new JournalChangeDto("reason", null, "spent")]);
    }
}

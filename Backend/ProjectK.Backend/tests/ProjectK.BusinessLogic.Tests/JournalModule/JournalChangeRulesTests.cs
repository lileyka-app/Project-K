using System.Text.Json;
using ProjectK.Common.Dtos.JournalModule;
using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Rules.JournalModule;
using ProjectK.Common.Rules.MemberModule;

namespace ProjectK.BusinessLogic.Tests.JournalModule;

public class JournalChangeRulesTests
{
    [Fact]
    public void Of_KeepsOnlyWhatChanged()
    {
        var changes = JournalChangeRules.Of(
            ("level", MemberAwardLevel.First, MemberAwardLevel.Second),
            ("note", "та сама", "та сама"),
            ("dateAcquired", new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc)));

        changes.Should().Equal(new JournalChangeDto("level", "First", "Second"));
    }

    [Fact]
    public void Of_TreatsAnEmptyStringAsNoValue()
    {
        JournalChangeRules.Of(("note", "", null)).Should().BeEmpty();
    }

    /// <summary>Every field the card can hide is a field the journal never holds a value of.</summary>
    [Fact]
    public void EveryPrivateField_IsRedacted()
    {
        var privateFields = MemberDataFieldRules.All.SelectMany(group => group.Fields).ToList();

        var changes = JournalChangeRules.Of(privateFields.Select(field => (field, (object?)"before", (object?)"after")).ToArray());

        changes.Should().HaveCount(privateFields.Count)
            .And.OnlyContain(change => change.Redacted && change.From == null && change.To == null);
    }

    [Fact]
    public void AddedAndRemoved_RecordOnlyFieldsWithAValue()
    {
        JournalChangeRules.Added(("level", MemberWarningLevel.Level1), ("note", null))
            .Should().Equal(new JournalChangeDto("level", null, "Level1"));
        JournalChangeRules.Removed(("level", MemberWarningLevel.Level1), ("note", null))
            .Should().Equal(new JournalChangeDto("level", "Level1", null));
    }

    [Fact]
    public void Format_WritesDatesWithoutATime_WhenThereIsNone()
    {
        JournalChangeRules.Format(new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc)).Should().Be("2026-05-01");
        JournalChangeRules.Format(new DateOnly(2026, 5, 1)).Should().Be("2026-05-01");
        JournalChangeRules.Format(new DateTime(2026, 5, 1, 9, 30, 0, DateTimeKind.Utc)).Should().Be("2026-05-01T09:30:00Z");
    }

    [Fact]
    public void AChange_SerializesWithoutItsEmptyParts()
    {
        JsonSerializer.Serialize(new JournalChangeDto("phoneNumber", null, null, Redacted: true))
            .Should().Be("""{"field":"phoneNumber","redacted":true}""");
        JsonSerializer.Serialize(new JournalChangeDto("level", null, "First"))
            .Should().Be("""{"field":"level","to":"First"}""");
        JsonSerializer.Deserialize<JournalChangeDto>("""{"field":"note","from":"a","to":"b"}""")
            .Should().Be(new JournalChangeDto("note", "a", "b"));
    }
}

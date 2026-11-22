using System.Text.Json;
using FluentAssertions;
using ProjectK.Common.Dtos.AuditModule;
using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Rules.AuditModule;
using ProjectK.Common.Rules.MemberModule;

namespace ProjectK.BusinessLogic.Tests.AuditModule;

public class AuditChangeRulesTests
{
    [Fact]
    public void Of_KeepsOnlyWhatChanged()
    {
        var changes = AuditChangeRules.Of(
            ("level", MemberAwardLevel.First, MemberAwardLevel.Second),
            ("note", "та сама", "та сама"),
            ("dateAcquired", new DateTime(2026, 5, 1), new DateTime(2026, 5, 1)));

        changes.Should().Equal(new AuditChangeDto("level", "First", "Second"));
    }

    [Fact]
    public void Of_TreatsAnEmptyStringAsNoValue()
    {
        AuditChangeRules.Of(("note", "", null)).Should().BeEmpty();
    }

    /// <summary>Every field the card can hide is a field the journal never holds a value of.</summary>
    [Fact]
    public void EveryPrivateField_IsRedacted()
    {
        var privateFields = MemberDataFieldRules.All.SelectMany(group => group.Fields).ToList();

        var changes = AuditChangeRules.Of(privateFields.Select(field => (field, (object?)"before", (object?)"after")).ToArray());

        changes.Should().HaveCount(privateFields.Count)
            .And.OnlyContain(change => change.Redacted && change.From == null && change.To == null);
    }

    [Fact]
    public void AddedAndRemoved_RecordOnlyFieldsWithAValue()
    {
        AuditChangeRules.Added(("level", MemberWarningLevel.Level1), ("note", null))
            .Should().Equal(new AuditChangeDto("level", null, "Level1"));
        AuditChangeRules.Removed(("level", MemberWarningLevel.Level1), ("note", null))
            .Should().Equal(new AuditChangeDto("level", "Level1", null));
    }

    [Fact]
    public void Format_WritesDatesWithoutATime_WhenThereIsNone()
    {
        AuditChangeRules.Format(new DateTime(2026, 5, 1)).Should().Be("2026-05-01");
        AuditChangeRules.Format(new DateOnly(2026, 5, 1)).Should().Be("2026-05-01");
        AuditChangeRules.Format(new DateTime(2026, 5, 1, 9, 30, 0, DateTimeKind.Utc)).Should().Be("2026-05-01T09:30:00Z");
    }

    [Fact]
    public void AChange_SerializesWithoutItsEmptyParts()
    {
        JsonSerializer.Serialize(new AuditChangeDto("phoneNumber", null, null, Redacted: true))
            .Should().Be("""{"field":"phoneNumber","redacted":true}""");
        JsonSerializer.Serialize(new AuditChangeDto("level", null, "First"))
            .Should().Be("""{"field":"level","to":"First"}""");
        JsonSerializer.Deserialize<AuditChangeDto>("""{"field":"note","from":"a","to":"b"}""")
            .Should().Be(new AuditChangeDto("note", "a", "b"));
    }
}

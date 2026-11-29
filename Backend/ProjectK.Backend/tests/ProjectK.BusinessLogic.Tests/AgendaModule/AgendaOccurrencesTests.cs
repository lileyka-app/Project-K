using FluentAssertions;
using ProjectK.Common.Entities.AgendaModule;
using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Rules.AgendaModule;

namespace ProjectK.BusinessLogic.Tests.AgendaModule;

public class AgendaOccurrencesTests
{
    // A Monday 16:00.
    private static readonly DateTime SeriesStart = new(2026, 10, 5, 16, 0, 0, DateTimeKind.Utc);

    private static AgendaItem OneOff() => new()
    {
        Kind = AgendaItemKind.Event,
        StartUtc = DateTime.SpecifyKind(SeriesStart, DateTimeKind.Unspecified),
        RecurrenceFrequency = RecurrenceFrequency.None
    };

    private static AgendaItem Weekly() => new()
    {
        Kind = AgendaItemKind.Event,
        StartUtc = DateTime.SpecifyKind(SeriesStart, DateTimeKind.Unspecified),
        EndUtc = DateTime.SpecifyKind(SeriesStart.AddHours(2), DateTimeKind.Unspecified),
        RecurrenceFrequency = RecurrenceFrequency.Weekly,
        RecurrenceInterval = 1,
        RecurrenceByWeekday = 1 << (int)DayOfWeek.Monday
    };

    [Fact]
    public void OneOff_WithoutOccurrence_ResolvesToNull()
    {
        AgendaRecurrenceRules.TryResolveKey(OneOff(), null, TimeZoneInfo.Utc, out var key).Should().BeTrue();
        key.Should().BeNull();
    }

    [Fact]
    public void OneOff_NamingItsOwnStart_ResolvesToNull()
    {
        AgendaRecurrenceRules.TryResolveKey(OneOff(), SeriesStart, TimeZoneInfo.Utc, out var key).Should().BeTrue();
        key.Should().BeNull();
    }

    [Fact]
    public void OneOff_NamingAnotherDay_IsRefused()
    {
        AgendaRecurrenceRules.TryResolveKey(OneOff(), SeriesStart.AddDays(1), TimeZoneInfo.Utc, out _).Should().BeFalse();
    }

    [Fact]
    public void Series_WithoutOccurrence_IsRefused()
    {
        AgendaRecurrenceRules.TryResolveKey(Weekly(), null, TimeZoneInfo.Utc, out _).Should().BeFalse();
    }

    [Fact]
    public void Series_OnARealOccurrence_ResolvesToThatStart()
    {
        var thirdMonday = SeriesStart.AddDays(14);

        AgendaRecurrenceRules.TryResolveKey(Weekly(), thirdMonday, TimeZoneInfo.Utc, out var key).Should().BeTrue();

        key.Should().Be(thirdMonday);
        key!.Value.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void Series_OnADayItDoesNotMeet_IsRefused()
    {
        AgendaRecurrenceRules.TryResolveKey(Weekly(), SeriesStart.AddDays(1), TimeZoneInfo.Utc, out _).Should().BeFalse();
        AgendaRecurrenceRules.TryResolveKey(Weekly(), SeriesStart.AddDays(7).AddMinutes(30), TimeZoneInfo.Utc, out _).Should().BeFalse();
        AgendaRecurrenceRules.TryResolveKey(Weekly(), SeriesStart.AddDays(-7), TimeZoneInfo.Utc, out _).Should().BeFalse();
    }

    [Fact]
    public void Series_PastItsEnd_IsRefused()
    {
        var item = Weekly();
        item.RecurrenceEndUtc = SeriesStart.AddDays(7);

        AgendaRecurrenceRules.TryResolveKey(item, SeriesStart.AddDays(7), TimeZoneInfo.Utc, out _).Should().BeTrue();
        AgendaRecurrenceRules.TryResolveKey(item, SeriesStart.AddDays(14), TimeZoneInfo.Utc, out _).Should().BeFalse();
    }

    [Fact]
    public void KeyOf_IsNullForOneOff_AndTheStartForSeries()
    {
        AgendaRecurrenceRules.KeyOf(OneOff(), SeriesStart).Should().BeNull();
        AgendaRecurrenceRules.KeyOf(Weekly(), SeriesStart.AddDays(7)).Should().Be(SeriesStart.AddDays(7));
    }
}

using ProjectK.BusinessLogic.Modules.DuesModule.Models;
using ProjectK.BusinessLogic.Modules.DuesModule.Rules;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Dtos.KraiModule;
using ProjectK.Common.Models.DuesModule;
using ProjectK.Common.Rules.AgendaModule;

namespace ProjectK.BusinessLogic.Tests.KraiModule;

/// <summary>What a kurin takes from its край's profile: the zone its week runs in, and the currency, number format and clock of its вкладка.</summary>
public class KurinLocaleTests
{
    private static readonly Guid Kurin = Guid.NewGuid();

    private static Mock<IKraiModule> Profile(string timeZone)
    {
        var profiles = new Mock<IKraiModule>();
        profiles.Setup(p => p.GetForKurinAsync(Kurin, It.IsAny<CancellationToken>())).ReturnsAsync(new KraiProfileDto(
            "cz", "Чехія", 1, new KraiCatalogSettingsDto(["cz"], []), new KraiLocaleSettingsDto("CZK", timeZone, "cs-CZ"), KraiCardFieldsSettingsDto.Default, KraiDuesSettingsDto.Default));
        return profiles;
    }

    [Fact]
    public async Task AKurin_CountsItsWeek_InItsKraisZone()
    {
        var zone = await Profile("Europe/Prague").Object.ForKurinAsync(Kurin, default);

        zone.Id.Should().Be("Europe/Prague");
    }

    [Fact]
    public async Task AnUnknownKurin_UsesTheInstanceZone_AndHryvnias()
    {
        var profiles = new Mock<IKraiModule>().Object;

        (await profiles.ForKurinAsync(Kurin, default)).Should().Be(AgendaRecurrenceRules.DefaultZone);
        (await profiles.GetForKurinAsync(Kurin, default)).ToDuesKrai().Should().Be(DuesKraiModel.Default);
    }

    [Fact]
    public async Task AKurin_CountsItsDues_InItsKraisCurrency_AndWritesThemItsWay()
    {
        var krai = (await Profile("Europe/Prague").Object.GetForKurinAsync(Kurin, default)).ToDuesKrai();

        krai.Currency.Should().Be("CZK");
        krai.NumberLocale.Should().Be("cs-CZ");
        krai.Zone.Id.Should().Be("Europe/Prague");
    }

    [Fact]
    public async Task AKurinsQuarter_TurnsAtMidnightInItsKrai()
    {
        var prague = (await Profile("Europe/Prague").Object.GetForKurinAsync(Kurin, default)).ToDuesKrai();
        var toronto = (await Profile("America/Toronto").Object.GetForKurinAsync(Kurin, default)).ToDuesKrai();
        var lateOn31March = new DateTimeOffset(2026, 3, 31, 23, 30, 0, TimeSpan.Zero);

        prague.QuarterOf(lateOn31March).Should().Be(new Common.Models.DuesModule.DuesQuarterModel(2026, 2));
        toronto.QuarterOf(lateOn31March).Should().Be(new Common.Models.DuesModule.DuesQuarterModel(2026, 1));
        prague.Today(lateOn31March).Should().Be(new DateOnly(2026, 4, 1));
    }

    [Fact]
    public async Task ASeries_StaysAtItsLocalHour_AcrossTheKraisClockChange()
    {
        // 18:00 in Toronto on Monday 26 October 2026, a week before Canada's clocks go back.
        var zone = await Profile("America/Toronto").Object.ForKurinAsync(Kurin, default);
        var start = new DateTime(2026, 10, 26, 22, 0, 0, DateTimeKind.Unspecified);
        var item = new Common.Entities.AgendaModule.AgendaItem
        {
            Kind = Common.Enums.AgendaModule.AgendaItemKind.Event,
            StartUtc = start,
            RecurrenceFrequency = Common.Enums.AgendaModule.RecurrenceFrequency.Weekly,
            RecurrenceInterval = 1,
            RecurrenceByWeekday = 1 << (int)DayOfWeek.Monday
        };

        var occurrences = AgendaRecurrenceRules.Expand(item, new DateTime(2026, 10, 25, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 11, 4, 0, 0, 0, DateTimeKind.Utc), zone).ToList();

        occurrences.Select(o => o.StartUtc.Hour).Should().Equal(22, 23);
    }
}

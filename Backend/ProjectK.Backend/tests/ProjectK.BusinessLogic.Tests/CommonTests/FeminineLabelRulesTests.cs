using ProjectK.Common.Rules.KurinModule;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Tests.CommonTests;

/// <summary>A пластунка reads as one: her ступінь and her role take the feminine form; a пластун's stay as they were.</summary>
public class FeminineLabelRulesTests
{
    [Theory]
    [InlineData(PlastLevel.Skob, null, false, "пл. скоб")]
    [InlineData(PlastLevel.Skob, null, true, "пл. вірл.")]
    [InlineData(PlastLevel.HetmanskiySkob, null, false, "пл. гетьм. скоб")]
    [InlineData(PlastLevel.HetmanskiySkob, null, true, "пл. гетьм. вірл.")]
    [InlineData(PlastLevel.Starshoplastun, PlastLevel.Skob, true, "ст. пл. вірл.")]
    [InlineData(PlastLevel.Starshoplastun, PlastLevel.HetmanskiySkob, true, "ст. пл. гетьм. вірл.")]
    [InlineData(PlastLevel.Starshoplastun, PlastLevel.HetmanskiySkob, false, "ст. пл. гетьм. скоб")]
    [InlineData(PlastLevel.Starshoplastun, null, true, "ст. пл.")]
    [InlineData(PlastLevel.Uchasnyk, null, true, "пл. уч.")]
    [InlineData(PlastLevel.Senior, PlastLevel.Skob, true, "пл. сен.")]
    public void APersonsLevel_ReadsInTheirOwnForm(PlastLevel level, PlastLevel? carried, bool isPlastunka, string expected) =>
        PlastLevelRules.Of(level, carried, isPlastunka).Should().Be(expected);

    [Fact]
    public void AHeadingForEveryone_StaysNeutral() =>
        PlastLevelRules.Of(PlastLevel.Skob).Should().Be("пл. скоб / вірл.");

    [Theory]
    [InlineData(OfficeRole.Kurinnuy, "Курінний", "Курінна")]
    [InlineData(OfficeRole.Hurtkoviy, "Гуртковий", "Гурткова")]
    [InlineData(OfficeRole.Suddya, "Суддя", "Суддя")]
    [InlineData(OfficeRole.Pysar, "Писар", "Писарка")]
    [InlineData(OfficeRole.Skarbnyk, "Скарбник", "Скарбникарка")]
    [InlineData(OfficeRole.Horunjiy, "Хорунжий", "Хорунжа")]
    [InlineData(OfficeRole.Gospodar, "Господар", "Господарниця")]
    [InlineData(OfficeRole.Hronikar, "Хронікар", "Хронікарка")]
    [InlineData(OfficeRole.Instruktor, "Інструктор", "Інструкторка")]
    [InlineData(OfficeRole.Zvyazkovyi, "Зв'язковий", "Зв'язкова")]
    [InlineData(OfficeRole.Vykhovnyk, "Впорядник", "Впорядниця")]
    [InlineData(OfficeRole.OtherKurin, "Інша курінна роль", "Інша курінна роль")]
    [InlineData(OfficeRole.OtherGroup, "Інша гурткова роль", "Інша гурткова роль")]
    public void ARole_ReadsForAPlastunOrAPlastunka(OfficeRole role, string plastun, string plastunka)
    {
        KurinReportRules.LeadershipRole(role).Should().Be(plastun);
        KurinReportRules.LeadershipRole(role, isPlastunka: true).Should().Be(plastunka);
    }

    [Fact]
    public void ARoleTheKurinRenamed_KeepsItsOneName()
    {
        var names = new Dictionary<OfficeRole, string> { [OfficeRole.Pysar] = "Скриптор" };

        KurinRoleRules.Label(OfficeRole.Pysar, names, isPlastunka: true).Should().Be("Скриптор");
        KurinRoleRules.Label(OfficeRole.Vykhovnyk, names, isPlastunka: true).Should().Be("Впорядниця");
    }

    [Fact]
    public void AReportCell_ForAPlastunka_ReadsHerForm() =>
        KurinReportRules.PlastLevel(PlastLevel.Skob, isPlastunka: true).Should().Be("пл. вірл.");
}

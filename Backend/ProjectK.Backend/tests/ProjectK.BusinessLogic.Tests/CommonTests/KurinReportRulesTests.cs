using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Rules.KurinModule;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Tests.CommonTests;

/// <summary>
/// The report's labels. Every enum value must have one: the frontend mirrors these tables, and a
/// value left unnamed on one side would print as its raw enum name. Ступені are read from
/// <see cref="PlastLevelRules"/>, so the report, the реєстр and its .xlsx share one wording.
/// </summary>
public sealed class KurinReportRulesTests
{
    public static TheoryData<OfficeRole> OfficeRoles()
    {
        var data = new TheoryData<OfficeRole>();
        foreach (var role in Enum.GetValues<OfficeRole>())
        {
            data.Add(role);
        }

        return data;
    }

    public static TheoryData<PlastLevel> PlastLevels()
    {
        var data = new TheoryData<PlastLevel>();
        foreach (var level in Enum.GetValues<PlastLevel>())
        {
            data.Add(level);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(OfficeRoles))]
    public void EveryLeadershipRole_HasALabel(OfficeRole role)
    {
        var label = KurinReportRules.LeadershipRole(role);

        Assert.True(label != role.ToString(), $"{role} would print as its enum name in the report.");
    }

    [Theory]
    [MemberData(nameof(PlastLevels))]
    public void EveryPlastLevel_HasALabel(PlastLevel level)
    {
        var label = KurinReportRules.PlastLevel(level);

        Assert.True(label != level.ToString(), $"{level} would print as its enum name in the report.");
    }

    [Theory]
    [InlineData(MemberWarningLevel.Level1, "1-а пересторога")]
    [InlineData(MemberWarningLevel.Level2, "2-а пересторога")]
    [InlineData(MemberWarningLevel.Level3, "3-а пересторога")]
    public void WarningLevel_ShouldUseHumanReadableLabels(MemberWarningLevel level, string expected)
    {
        Assert.Equal(expected, KurinReportRules.WarningLevel(level));
    }

    [Theory]
    [InlineData(MemberAwardLevel.First, "1-е відзначення")]
    [InlineData(MemberAwardLevel.Second, "2-е відзначення")]
    [InlineData(MemberAwardLevel.Third, "3-е відзначення")]
    [InlineData(MemberAwardLevel.Fourth, "4-е відзначення")]
    public void AwardLevel_ShouldUseHumanReadableLabels(MemberAwardLevel level, string expected)
    {
        Assert.Equal(expected, KurinReportRules.AwardLevel(level));
    }

    /// <summary>
    /// The звіт says what the реєстр says. It used to have wording of its own — «Скоб» here,
    /// «пл. скоб / вірл.» on screen — so both are pinned to <see cref="PlastLevelRules"/> and a
    /// change to one is a change to both.
    /// </summary>
    [Theory]
    [InlineData(PlastLevel.Entry)]
    [InlineData(PlastLevel.Uchasnyk)]
    [InlineData(PlastLevel.Skob)]
    [InlineData(PlastLevel.SeniorKerivnytstva)]
    public void PlastLevel_ShouldSayWhatTheRegistrySays(PlastLevel level)
    {
        Assert.Equal(PlastLevelRules.Of(level), KurinReportRules.PlastLevel(level));
    }

    [Fact]
    public void PlastLevel_ShouldUseHumanReadableLabels()
    {
        Assert.Equal("пл. скоб / вірл.", KurinReportRules.PlastLevel(PlastLevel.Skob));
        Assert.Equal("-", KurinReportRules.PlastLevel(null));
    }
}

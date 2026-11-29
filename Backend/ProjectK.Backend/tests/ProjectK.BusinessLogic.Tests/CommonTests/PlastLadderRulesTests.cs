using FluentAssertions;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Tests.CommonTests;

/// <summary>The branch a person belongs to is read off their ступінь first and their kurin second.</summary>
public class PlastLadderRulesTests
{
    [Theory]
    [InlineData(PlastLevel.Entry, Ulad.UPYu)]
    [InlineData(PlastLevel.Prykhylnyk, Ulad.UPYu)]
    [InlineData(PlastLevel.HetmanskiySkob, Ulad.UPYu)]
    [InlineData(PlastLevel.Starshoplastun, Ulad.USP)]
    [InlineData(PlastLevel.Senior, Ulad.UPS)]
    [InlineData(PlastLevel.SeniorKerivnytstva, Ulad.UPS)]
    public void EveryStupin_BelongsToOneBranch(PlastLevel level, Ulad branch) =>
        PlastLevelRules.BranchOf(level).Should().Be(branch);

    // Prykhylnyk is 10 by number and second on the ladder: the ladder wins.
    [Fact]
    public void Highest_GoesByTheLadder_NotTheNumber()
    {
        PlastLevelRules.Highest([PlastLevel.Prykhylnyk, PlastLevel.Uchasnyk]).Should().Be(PlastLevel.Uchasnyk);
        PlastLevelRules.Highest([PlastLevel.Entry, PlastLevel.Senior, PlastLevel.Skob]).Should().Be(PlastLevel.Senior);
        PlastLevelRules.Highest([]).Should().BeNull();
    }

    [Fact]
    public void AVporiadnykWithASeniorStupin_IsNotAYouth_EvenInAYouthKurin() =>
        PlastLevelRules.PersonalUlad([PlastLevel.Skob, PlastLevel.Starshoplastun], Ulad.UPYu).Should().Be(Ulad.USP);

    [Fact]
    public void WithoutASeniorStupin_TheKurinDecides()
    {
        PlastLevelRules.PersonalUlad([PlastLevel.Skob], Ulad.UPYu).Should().Be(Ulad.UPYu);
        PlastLevelRules.PersonalUlad([], Ulad.USP).Should().Be(Ulad.USP);
        PlastLevelRules.PersonalUlad([], null).Should().Be(Ulad.UPYu);
    }
}

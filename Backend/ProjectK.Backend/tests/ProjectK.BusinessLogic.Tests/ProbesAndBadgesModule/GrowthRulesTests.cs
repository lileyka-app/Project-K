using FluentAssertions;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Rules;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;
using ProjectK.Common.Enums.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Tests.ProbesAndBadgesModule;

public class GrowthRulesTests
{
    private static readonly string[] Catalog = ["first", "second", "third"];

    [Fact]
    public void TheProbaInProgress_ComesFirst_WhateverItsPlaceInTheCatalogue() =>
        GrowthRules.CurrentProbeId(Catalog, [("first", ProbeProgressStatus.Verified), ("third", ProbeProgressStatus.InProgress), ("second", ProbeProgressStatus.Completed)])
            .Should().Be("third");

    [Fact]
    public void OneWaitingToBeVerified_IsStillTheirs() =>
        GrowthRules.CurrentProbeId(Catalog, [("first", ProbeProgressStatus.Completed)]).Should().Be("first");

    [Fact]
    public void NothingStarted_PointsAtTheFirstNotYetVerified() =>
        GrowthRules.CurrentProbeId(Catalog, [("first", ProbeProgressStatus.Verified)]).Should().Be("second");

    [Fact]
    public void EveryProbaVerified_LeavesNothingToShow() =>
        GrowthRules.CurrentProbeId(Catalog, Catalog.Select(id => (id, ProbeProgressStatus.Verified))).Should().BeNull();
}

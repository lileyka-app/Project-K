using FluentAssertions;
using Moq;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.Catalog;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Dtos.KraiModule;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Enums.Shared;

namespace ProjectK.BusinessLogic.Tests.ProbesAndBadgesModule;

public class KurinCatalogTests
{
    private readonly Mock<IKraiModule> _profiles = new();
    private readonly Mock<IBadgesCatalogService> _badges = new();
    private readonly KurinCatalogService _catalog;
    private readonly Guid _kurinKey = Guid.NewGuid();

    public KurinCatalogTests()
    {
        _badges.Setup(c => c.GetAll()).Returns(
        [
            Badge("ua-1", "ua"),
            Badge("ua-2", "ua"),
            Badge("pl-1", "pl"),
            Badge("none", ""),
        ]);
        _catalog = new KurinCatalogService(_profiles.Object, _badges.Object);
    }

    private static BadgeDto Badge(string id, string krai) =>
        new(id, id, "", "", "", "", null, "", "", "", [], [], "", []) { KraiCode = krai };

    private void Given(IReadOnlyList<string> badgeSources, IReadOnlyList<string>? hiddenBadges = null)
    {
        _profiles.Setup(p => p.GetForKurinAsync(_kurinKey, It.IsAny<CancellationToken>())).ReturnsAsync(new KraiProfileDto(
            "ua", "Україна", 1,
            new KraiCatalogSettingsDto(badgeSources, hiddenBadges ?? []),
            new KraiLocaleSettingsDto("UAH", "Europe/Kyiv", "uk-UA"),
            KraiCardFieldsSettingsDto.Default, KraiDuesSettingsDto.Default));
    }

    [Fact]
    public async Task AKurin_IsOfferedOnlyTheBadgesOfItsSources()
    {
        Given(["ua"]);

        var view = await _catalog.ForAsync(_kurinKey);

        view!.Badges.Select(b => b.Id).Should().Equal("ua-1", "ua-2");
        view.OffersBadge("pl-1").Should().BeFalse();
        view.OffersBadge("none").Should().BeFalse();
    }

    [Fact]
    public async Task SeveralSources_AreAllOffered()
    {
        Given(["ua", "pl"]);

        var view = await _catalog.ForAsync(_kurinKey);

        view!.Badges.Select(b => b.Id).Should().Equal("ua-1", "ua-2", "pl-1");
    }

    [Fact]
    public async Task HiddenEntries_AreNotOffered()
    {
        Given(["ua"], hiddenBadges: ["ua-2"]);

        var view = await _catalog.ForAsync(_kurinKey);

        view!.Badges.Select(b => b.Id).Should().Equal("ua-1");
        view.OffersBadge("ua-2").Should().BeFalse();
    }

    [Fact]
    public async Task AMissingKurin_HasNoCatalog()
    {
        (await _catalog.ForAsync(Guid.NewGuid())).Should().BeNull();

        var result = await new GetKurinBadgesQueryHandler(_catalog).Handle(new GetKurinBadgesQuery(Guid.NewGuid()), default);
        result.Type.Should().Be(ResultType.NotFound);
    }
}

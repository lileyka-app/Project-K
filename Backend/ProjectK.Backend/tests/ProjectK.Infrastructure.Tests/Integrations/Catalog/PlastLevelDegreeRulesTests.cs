using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Enums.ProbesAndBadgesModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Rules.Shared;
using ProjectK.Infrastructure.BackgroundServices;
using ProjectK.Infrastructure.Integrations.Catalog;

namespace ProjectK.Infrastructure.Tests.Integrations.Catalog;

/// <summary>
/// Every ступінь a card can hold has its відзнака in the catalogue Lilejka ships with, a пластун's and
/// a пластунка's apart; only the day of joining has none.
/// </summary>
public class PlastLevelDegreeRulesTests
{
    private static IReadOnlyDictionary<string, CatalogAwardDto> SeedDegrees()
    {
        using var stream = typeof(CatalogSyncBackgroundService).Assembly.GetManifestResourceStream(CatalogSyncBackgroundService.SeedResourceName)!;
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return CatalogMapping.ToState(CatalogDownloadService.Parse(buffer.ToArray()), "seed", null).AwardsById;
    }

    [Fact]
    public void EveryStupin_IsInTheCatalogue_ForAPlastunAndAPlastunka()
    {
        var degrees = SeedDegrees();

        foreach (var level in Enum.GetValues<PlastLevel>().Where(level => level != PlastLevel.Entry))
        {
            foreach (var plastunka in new[] { false, true })
            {
                var id = PlastLevelCatalogRules.CatalogId(level, plastunka);
                Assert.NotNull(id);
                Assert.True(degrees.TryGetValue(id!, out var degree), $"{level} ({(plastunka ? "пластунка" : "пластун")}): {id} is not in the catalogue");
                Assert.Equal(CatalogAwardKind.PlastLevel, degree!.Kind);
            }
        }

        Assert.Null(PlastLevelCatalogRules.CatalogId(PlastLevel.Entry, false));
        Assert.Equal("usp-starsha-plastunka", PlastLevelCatalogRules.CatalogId(PlastLevel.Starshoplastun, true));
    }
}

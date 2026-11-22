using Moq;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Dtos.KraiModule;

namespace ProjectK.BusinessLogic.Tests.TestHelpers;

/// <summary>A край for the dues rules: Czech money and clock, and the kurins hand up the way <c>upstream</c> says.</summary>
public static class KraiProfiles
{
    public static IKraiProfileDirectory Paying(Guid kurinKey, string upstream)
    {
        var profiles = new Mock<IKraiProfileDirectory>();
        profiles.Setup(p => p.GetForKurinAsync(kurinKey, It.IsAny<CancellationToken>())).ReturnsAsync(new KraiProfileDto(
            "cz", "Чехія", 1, new KraiCatalogSettingsDto(["cz"], []), new KraiLocaleSettingsDto("CZK", "Europe/Prague", "cs-CZ"),
            KraiCardFieldsSettingsDto.Default, new KraiDuesSettingsDto(upstream)));
        return profiles.Object;
    }
}

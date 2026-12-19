using ProjectK.Common.Models.MemberModule;
using ProjectK.Infrastructure.Integrations.Reports;
using QuestPDF.Infrastructure;

namespace ProjectK.Infrastructure.Tests.Integrations.Reports;

public sealed class LifeStoryPdfServiceTests
{
    private static string Render(LifeStoryDataModel story)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        return System.Text.Encoding.ASCII.GetString(new LifeStoryPdfService().Render(story, "Europe/Kyiv"));
    }

    [Fact]
    public void Render_WithSections_ProducesAPdf()
    {
        var body = Render(new LifeStoryDataModel("Тарас Шевченко", DateTime.UtcNow,
        [
            new LifeStorySectionModel("Членства", [new LifeStoryRowModel("01.09.2015 – дотепер", "Курінь ч. 47", "гурток Леви")]),
            new LifeStorySectionModel("Вишколи", [new LifeStoryRowModel("01.07.2024 – 10.07.2024", "12-й КВЗ", "комендант: Ярема")])
        ]));

        Assert.StartsWith("%PDF-1.", body);
    }

    [Fact]
    public void Render_WithNothingWritten_StillProducesAPdf()
    {
        Assert.StartsWith("%PDF-1.", Render(new LifeStoryDataModel("Тарас Шевченко", DateTime.UtcNow, [])));
    }
}

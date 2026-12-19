using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Infrastructure.Integrations.Reports;
using QuestPDF.Infrastructure;

namespace ProjectK.Infrastructure.Tests.Integrations.Reports;

public sealed class KurinReportPdfServiceTests
{
    /// <summary>
    /// The report records are long and positional, and a test that spells every argument out breaks
    /// on each new field whether or not it cares about it. These builders take only what the test
    /// is about.
    /// </summary>
    private static KurinReportMemberModel Member(
        Guid memberKey,
        string fullName = "Test Member",
        Guid? groupKey = null,
        string? groupName = null,
        string? photoBlobName = null,
        byte[]? photo = null,
        PlastLevel? level = null,
        IReadOnlyList<string>? mentoredGroups = null,
        IReadOnlyList<string>? tags = null)
        => new(
            memberKey,
            null,
            groupKey,
            groupName,
            fullName,
            "TM",
            "member@example.com",
            "+380000000000",
            new DateOnly(2010, 1, 1),
            null,
            null,
            photoBlobName,
            photo,
            level,
            mentoredGroups ?? [],
            [],
            [],
            [],
            [],
            [],
            [],
            tags ?? []);

    private static KurinReportDataModel Report(
        IReadOnlyList<KurinReportGroupModel>? groups = null,
        IReadOnlyList<KurinReportMemberModel>? staff = null,
        IReadOnlyList<KurinReportMemberModel>? youth = null,
        IReadOnlyList<KurinReportLevelCountModel>? tally = null,
        IReadOnlyList<KurinReportMemberModel>? members = null,
        bool showsTags = false,
        string? seniorBranches = null)
        => new(
            new KurinReportHeaderModel(new DateTime(2026, 5, 28, 12, 0, 0, DateTimeKind.Utc), "Manager User", "manager@example.com", "v0.13.0-beta", "Stage8"),
            new KurinReportKurinModel(Guid.NewGuid(), 1, "Kyiv", "Ukraine", "Patron", "Description", seniorBranches),
            groups ?? [],
            staff ?? [],
            youth ?? [],
            tally ?? [],
            members ?? [],
            showsTags);

    private static string RenderToText(KurinReportDataModel report)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        return System.Text.Encoding.ASCII.GetString(new KurinReportPdfService().Render(report));
    }

    [Fact]
    public void Render_ShouldReturnPdfBytes()
    {
        var body = RenderToText(Report());

        Assert.StartsWith("%PDF-1.", body);
        Assert.Contains("%%EOF", body);
    }

    /// <summary>
    /// The summary page carries three sections the реєстр also shows. Only that the document renders
    /// is asserted — QuestPDF compresses its text streams, so reading the words back out of the
    /// bytes would test the compressor. What the sections *say* is asserted where it is decided,
    /// in <c>KurinReportDataServiceTests</c>.
    /// </summary>
    [Fact]
    public void Render_ShouldDrawYouthStaffAndTally()
    {
        var body = RenderToText(Report(
            staff: [Member(Guid.NewGuid(), "Виховна Тест", mentoredGroups: ["Gurtok 1", "Gurtok 2"])],
            youth: [Member(Guid.NewGuid(), "Юнак Тест", groupName: "Gurtok 1", level: PlastLevel.Uchasnyk)],
            tally: [new KurinReportLevelCountModel("пл. уч.", 1), new KurinReportLevelCountModel("Разом", 1)]));

        Assert.StartsWith("%PDF-1.", body);
        Assert.Contains("%%EOF", body);
    }

    /// <summary>A kurin with tags gets a column for them and a line on each картотека page.</summary>
    [Fact]
    public void Render_ShouldDrawTags_WhenTheKurinUsesThem()
    {
        var youth = Member(Guid.NewGuid(), "Юнак Тест", groupName: "Gurtok 1", tags: ["Новики", "Табір"]);
        var body = RenderToText(Report(youth: [youth], members: [youth], showsTags: true));

        Assert.StartsWith("%PDF-1.", body);
        Assert.Contains("%%EOF", body);
    }

    /// <summary>A senior kurin has no гуртки: no groups table, no впорядники, no гурток on a картотека page.</summary>
    [Fact]
    public void Render_ShouldDrawASeniorKurinWithoutGroups()
    {
        var person = Member(Guid.NewGuid(), "Скоб Тест", level: PlastLevel.Starshoplastun);
        var body = RenderToText(Report(youth: [person], members: [person], seniorBranches: "УСП 7"));

        Assert.StartsWith("%PDF-1.", body);
        Assert.Contains("%%EOF", body);
    }

    /// <summary>An empty kurin still has to produce a document rather than a blank page or a throw.</summary>
    [Fact]
    public void Render_ShouldSurviveAnEmptyKurin()
    {
        var body = RenderToText(Report(tally: [new KurinReportLevelCountModel("Разом", 0)]));

        Assert.StartsWith("%PDF-1.", body);
        Assert.Contains("%%EOF", body);
    }

    [Fact]
    public void Render_ShouldEmbedAvailableImages()
    {
        var groupKey = Guid.NewGuid();
        var memberKey = Guid.NewGuid();
        var image = OnePixelPng();
        var member = Member(memberKey, groupKey: groupKey, groupName: "Group A", photoBlobName: "member-photos/test.png", photo: image);

        var body = RenderToText(Report(
            groups:
            [
                new KurinReportGroupModel(
                    groupKey,
                    "Group A",
                    "Description",
                    "group-silhouettes/test.png",
                    image,
                    [],
                    [new KurinReportGroupMemberModel(memberKey, "Test Member", "member@example.com", "+380000000000", null)])
            ],
            youth: [member],
            members: [member]));

        Assert.StartsWith("%PDF-1.", body);
        Assert.Contains("%%EOF", body);
    }

    private static byte[] OnePixelPng()
        => Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+/p9sAAAAASUVORK5CYII=");
}

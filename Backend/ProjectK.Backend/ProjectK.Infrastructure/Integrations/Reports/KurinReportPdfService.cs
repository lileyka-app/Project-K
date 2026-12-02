using System.Globalization;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Rules.KurinModule;
using ProjectK.Common.Rules.Shared;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ProjectK.Infrastructure.Integrations.Reports;

public sealed partial class KurinReportPdfService : IKurinReportPdfService
{
    private const string PhoneLabel = "Телефон";
    private const string LevelLabel = "Ступінь";
    private const string TagsLabel = "Теги";

    /// <summary>
    /// Draws the report. Every timestamp in <paramref name="report"/> is UTC — that is how they are
    /// stored — and every one of them is printed in <paramref name="timeZoneId"/>, so a провід reads
    /// the hours their own clock showed when the thing happened.
    /// </summary>
    /// <param name="timeZoneId">
    /// An IANA zone the caller sends (the browser knows its own). Unknown or absent means UTC: the
    /// value comes from a request and must never be able to fail the report.
    /// </param>
    public byte[] Render(KurinReportDataModel report, string? timeZoneId = null)
    {
        var zone = ReportClockRules.Resolve(timeZoneId);

        return Document.Create(document =>
        {
            ComposeSummaryPage(document, report, zone);

            foreach (var group in report.Groups)
            {
                ComposeGroupPage(document, report, group, zone);
            }

            foreach (var member in report.Members)
            {
                ComposeMemberPage(document, report, member, zone);
            }
        }).GeneratePdf();
    }

    private static void ComposeSummaryPage(IDocumentContainer document, KurinReportDataModel report, TimeZoneInfo zone)
    {
        document.Page(page =>
        {
            ConfigurePage(page, report, zone);

            page.Content().Column(column =>
            {
                column.Spacing(14);
                column.Item().Element(container => ComposeKurinSummary(container, report));
                if (!report.Kurin.IsSenior)
                {
                    column.Item().Element(container => ComposeGroupsTable(container, report.Groups));
                }

                // Той самий порядок, що й на екрані реєстру: спершу юнаки, потім кадра, потім
                // чисельність. Провід читає одне поруч з іншим, і різний порядок змушував би
                // щоразу перевіряти, чи це та сама таблиця. Старший курінь гуртків не має, тож і кадри
                // виховників у ньому немає: усі його люди — члени.
                column.Item().Element(container => ComposeYouthSection(container, report.Youth, report.ShowsTags, report.Kurin.IsSenior));
                if (!report.Kurin.IsSenior)
                {
                    column.Item().Element(container => ComposeStaffSection(container, report.Staff, report.ShowsTags));
                }

                column.Item().Element(container => ComposeLevelTally(container, report.LevelTally, report.Kurin.IsSenior));
            });
        });
    }

    private static void ComposeGroupPage(IDocumentContainer document, KurinReportDataModel report, KurinReportGroupModel group, TimeZoneInfo zone)
    {
        document.Page(page =>
        {
            ConfigurePage(page, report, zone);

            page.Content().Column(column =>
            {
                column.Spacing(12);
                column.Item().Element(container => SectionHeader(container, $"Гурток: {group.Name}"));
                column.Item().Row(row =>
                {
                    row.ConstantItem(116).Element(container => ComposeGroupSilhouette(container, group));
                    row.RelativeItem().Element(container => KeyValueGrid(container, new[]
                    {
                        ("Сильветка", string.IsNullOrWhiteSpace(group.SilhouetteUrl) ? "Не завантажено" : group.SilhouetteUrl),
                        ("Впорядники", FormatList(group.MentorNames)),
                        ("Опис", group.Description ?? "-")
                    }));
                });
                column.Item().Element(container => ComposeGroupMembersTable(container, group.Members));
            });
        });
    }

    private static void ComposeMemberPage(IDocumentContainer document, KurinReportDataModel report, KurinReportMemberModel member, TimeZoneInfo zone)
    {
        document.Page(page =>
        {
            ConfigurePage(page, report, zone);

            page.Content().Column(column =>
            {
                column.Spacing(10);
                column.Item().Element(container => SectionHeader(container, $"Картотека: {member.FullName}"));
                column.Item().Row(row =>
                {
                    row.ConstantItem(92).Element(container => ComposePhotoPlaceholder(container, member));
                    row.RelativeItem().Element(container => KeyValueGrid(container, MemberFacts(report, member)));
                });

                // Проби, вмілості й відзначення — програма УПЮ; старший курінь її не веде, лише перестороги.
                if (!report.Kurin.IsSenior)
                {
                    column.Item().Element(container => ComposeProbeState(container, member));
                    column.Item().Element(container => ComposeBadges(container, member));
                }

                column.Item().Element(container => ComposeWarningsAndAwards(container, member, zone, withAwards: !report.Kurin.IsSenior));
                column.Item().Element(container => ComposeOffices(container, member));
            });
        });
    }

    // A person's facts on their картотека page; tags only when the kurin uses them, and no гурток or школа in a
    // senior kurin, whose people are adults outside any гурток.
    private static List<(string Label, string Value)> MemberFacts(KurinReportDataModel report, KurinReportMemberModel member)
    {
        var youth = !report.Kurin.IsSenior;
        var facts = new List<(string Label, string Value)> { ("Ініціали", member.Initials) };
        if (youth)
        {
            facts.Add(("Гурток", member.GroupName ?? "-"));
        }

        facts.Add(("Пошта", member.Email));
        facts.Add((PhoneLabel, member.PhoneNumber));
        facts.Add(("Дата народження", member.DateOfBirth.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
        facts.Add(("Адреса", member.Address ?? "-"));
        if (youth)
        {
            facts.Add(("Школа", member.School ?? "-"));
        }

        facts.Add((LevelLabel, KurinReportRules.PlastLevel(member.LatestPlastLevel, member.IsPlastunka)));
        facts.Add(("Діловодство", FormatList(CurrentOffices(member))));
        if (report.ShowsTags)
        {
            facts.Add((TagsLabel, FormatList(member.Tags)));
        }

        return facts;
    }

    private static void ConfigurePage(PageDescriptor page, KurinReportDataModel report, TimeZoneInfo zone)
    {
        page.Size(PageSizes.A4);
        page.Margin(32);
        // Lato, а не Arial: Arial у контейнері немає, тож рядок «Arial» нічого не давав — Skia
        // мовчки брала запасний шрифт, і ним щоразу виявлялася Lato, яку QuestPDF носить із собою.
        // Написано те, що справді вбудовується у файл; на машині з Arial звіт більше не виглядатиме
        // інакше, ніж у проді.
        page.DefaultTextStyle(style => style.FontSize(9).FontFamily(Fonts.Lato));

        page.Header().Element(container => ComposePageHeader(container, report, zone));
        page.Footer().AlignCenter().Text(text =>
        {
            text.DefaultTextStyle(style => style.FontSize(8).FontColor(Colors.Grey.Darken1));
            text.Span("Сторінка ");
            text.CurrentPageNumber();
            text.Span(" з ");
            text.TotalPages();
        });
    }

    private static void ComposePageHeader(IContainer container, KurinReportDataModel report, TimeZoneInfo zone)
    {
        container.PaddingBottom(8).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Row(row =>
        {
            row.RelativeItem().Column(column =>
            {
                column.Item().Text(Title(report.Kurin)).FontSize(15).Bold();
                if (report.Kurin.IsSenior && report.Kurin.NamedAfter is not null)
                {
                    column.Item().Text(report.Kurin.SeniorBranches!).FontSize(9).FontColor(Colors.Grey.Darken1);
                }
                column.Item().Text("Beta export звіту").FontSize(8).SemiBold().FontColor(Colors.Orange.Darken2);
                column.Item().Text($"Звіт сформовано: {ReportClockRules.Format(report.Header.GeneratedAtUtc, zone)} {ReportClockRules.Label(zone)}").FontSize(8).FontColor(Colors.Grey.Darken1);
            });

            row.RelativeItem().AlignRight().Column(column =>
            {
                column.Item().AlignRight().Text(report.Header.GeneratedByName).FontSize(9).SemiBold();
                if (!string.IsNullOrWhiteSpace(report.Header.GeneratedByEmail))
                {
                    column.Item().AlignRight().Text(report.Header.GeneratedByEmail).FontSize(8).FontColor(Colors.Grey.Darken1);
                }

                column.Item().AlignRight().Text(ReleaseDisplayRules.Label(report.Header.BackendVersion, report.Header.BackendCodename))
                    .FontSize(8)
                    .FontColor(Colors.Grey.Darken1);
            });
        });
    }

}

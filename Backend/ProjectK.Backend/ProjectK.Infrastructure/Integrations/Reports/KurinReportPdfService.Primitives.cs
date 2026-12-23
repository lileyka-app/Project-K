using System.Globalization;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Rules.KurinModule;
using ProjectK.Common.Rules.Shared;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ProjectK.Infrastructure.Integrations.Reports;

/// <summary>The small pieces every page is drawn from: plaques and silhouettes, placeholders, section headers and table cells.</summary>
public sealed partial class KurinReportPdfService
{
    /// <summary>The kurin's plaque; a підготовчий курінь has no number yet, so its plaque is blank.</summary>
    /// <summary>«Курінь #47»; a senior kurin by its own name, else its гілки.</summary>
    private static string Title(KurinReportKurinModel kurin)
        => kurin switch
        {
            { IsSenior: true } => kurin.NamedAfter ?? kurin.SeniorBranches!,
            { Number: int number } => $"Курінь #{number}",
            _ => "Підготовчий курінь"
        };

    private static void ComposeKurinSilhouette(IContainer container, int? number)
    {
        container
            .Width(90)
            .Height(120)
            .Border(2)
            .BorderColor(Colors.Blue.Darken2)
            .Background(Colors.Blue.Lighten5)
            .AlignCenter()
            .AlignMiddle()
            .Text(number?.ToString(CultureInfo.InvariantCulture) ?? string.Empty)
            .FontSize(42)
            .Bold()
            .FontColor(Colors.Blue.Darken2);
    }

    private static void ComposePhotoPlaceholder(IContainer container, KurinReportMemberModel member)
    {
        if (member.ProfilePhotoBytes is { Length: > 0 })
        {
            container
                .Width(82)
                .Height(108)
                .Border(1)
                .BorderColor(Colors.Grey.Lighten1)
                .Image(member.ProfilePhotoBytes)
                .FitArea();
            return;
        }

        container.Width(82).Height(108).Element(item => ComposeInitialsPlaceholder(
            item,
            member.Initials,
            string.IsNullOrWhiteSpace(member.ProfilePhotoUrl) ? "Фото не завантажено" : "Фото недоступне"));
    }

    private static void ComposeGroupSilhouette(IContainer container, KurinReportGroupModel group)
    {
        if (group.SilhouetteBytes is { Length: > 0 })
        {
            container
                .Width(96)
                .Height(96)
                .Border(1)
                .BorderColor(Colors.Grey.Lighten1)
                .Image(group.SilhouetteBytes)
                .FitArea();
            return;
        }

        container.Width(96).Height(96).Element(item => ComposeInitialsPlaceholder(
            item,
            group.Name.Length > 0 ? group.Name[..1].ToUpperInvariant() : "-",
            string.IsNullOrWhiteSpace(group.SilhouetteUrl) ? "Сильветка не завантажена" : "Сильветка недоступна"));
    }

    private static void ComposeInitialsPlaceholder(IContainer container, string initials, string caption)
    {
        container
            .Border(1)
            .BorderColor(Colors.Grey.Lighten1)
            .Background(Colors.Grey.Lighten4)
            .Padding(6)
            .Column(column =>
            {
                column.Item().AlignCenter().Text(initials).FontSize(20).Bold().FontColor(Colors.Grey.Darken2);
                column.Item().PaddingTop(6).Text(caption)
                    .FontSize(7)
                    .FontColor(Colors.Grey.Darken1)
                    .AlignCenter();
            });
    }

    private static void KeyValueGrid(IContainer container, IEnumerable<(string Label, string Value)> rows)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.ConstantColumn(90);
                columns.RelativeColumn();
            });

            foreach (var (label, value) in rows)
            {
                table.Cell().Element(KeyCell).Text(label).SemiBold();
                table.Cell().Element(ValueCell).Text(value);
            }
        });
    }

    private static void SectionHeader(IContainer container, string title)
    {
        container
            .PaddingVertical(4)
            .BorderBottom(1)
            .BorderColor(Colors.Blue.Lighten2)
            .Text(title)
            .FontSize(12)
            .Bold()
            .FontColor(Colors.Blue.Darken2);
    }

    private static void HeaderCell(TableDescriptor table, string value)
    {
        table.Cell()
            .Element(cell => cell.Background(Colors.Grey.Lighten3).BorderBottom(1).BorderColor(Colors.Grey.Lighten1).Padding(4))
            .Text(value)
            .SemiBold();
    }

    private static void BodyCell(TableDescriptor table, string value)
    {
        table.Cell()
            .Element(cell => cell.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4))
            .Text(value);
    }

    private static IContainer KeyCell(IContainer container)
        => container.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(3).PaddingRight(6);

    private static IContainer ValueCell(IContainer container)
        => container.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(3);
}

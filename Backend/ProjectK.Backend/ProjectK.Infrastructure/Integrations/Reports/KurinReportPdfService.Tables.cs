using System.Globalization;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Rules.KurinModule;
using ProjectK.Common.Rules.Shared;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ProjectK.Infrastructure.Integrations.Reports;

/// <summary>The kurin-wide tables: the kurin in brief, its гуртки, its youth and staff, the ступені tally and a гурток's people.</summary>
public sealed partial class KurinReportPdfService
{
    private static void ComposeKurinSummary(IContainer container, KurinReportDataModel report)
    {
        container.Column(column =>
        {
            column.Spacing(8);
            column.Item().Element(item => SectionHeader(item, "Інформація куреня"));
            column.Item().Row(row =>
            {
                // The red number plate is a УПЮ відзнака; a senior kurin's report goes without it.
                if (!report.Kurin.IsSenior)
                {
                    row.ConstantItem(110).Element(item => ComposeKurinSilhouette(item, report.Kurin.Number));
                }

                row.RelativeItem().Element(item => KeyValueGrid(item, report.Kurin.IsSenior
                    ? new[]
                    {
                        ("Улади й числа", report.Kurin.SeniorBranches!),
                        ("Назва", report.Kurin.NamedAfter ?? "-"),
                        ("Станиця", report.Kurin.Stanytsia ?? "-"),
                        ("Край / країна", report.Kurin.RegionOrCountry ?? "-"),
                        ("Опис", report.Kurin.Description ?? "-")
                    }
                    : new[]
                    {
                        ("Число куреня", report.Kurin.Number?.ToString(CultureInfo.InvariantCulture) ?? "підготовчий"),
                        ("Станиця", report.Kurin.Stanytsia ?? "-"),
                        ("Край / країна", report.Kurin.RegionOrCountry ?? "-"),
                        ("Ім. кого", report.Kurin.NamedAfter ?? "-"),
                        ("Опис", report.Kurin.Description ?? "-")
                    }));
            });
        });
    }

    private static void ComposeGroupsTable(IContainer container, IReadOnlyList<KurinReportGroupModel> groups)
    {
        container.Column(column =>
        {
            column.Spacing(6);
            column.Item().Element(item => SectionHeader(item, "Список гуртків"));

            if (groups.Count == 0)
            {
                column.Item().Text("Гуртків немає.").FontColor(Colors.Grey.Darken1);
                return;
            }

            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(1);
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(4);
                    columns.RelativeColumn(1);
                });

                HeaderCell(table, "№");
                HeaderCell(table, "Назва");
                HeaderCell(table, "Впорядник");
                HeaderCell(table, "Учас.");

                for (var i = 0; i < groups.Count; i++)
                {
                    var group = groups[i];
                    BodyCell(table, (i + 1).ToString(CultureInfo.InvariantCulture));
                    BodyCell(table, group.Name);
                    BodyCell(table, FormatList(group.MentorNames));
                    BodyCell(table, group.Members.Count.ToString(CultureInfo.InvariantCulture));
                }
            });
        });
    }

    private static void ComposeYouthSection(IContainer container, IReadOnlyList<KurinReportMemberModel> members, bool showsTags, bool senior)
    {
        container.Column(column =>
        {
            column.Spacing(6);
            column.Item().Element(item => SectionHeader(item, senior ? "Члени" : "Юнаки"));

            if (members.Count == 0)
            {
                column.Item().Text(senior ? "Членів немає." : "Юнаків немає.").FontColor(Colors.Grey.Darken1);
                return;
            }

            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(4);
                    if (!senior)
                    {
                        columns.RelativeColumn(3);
                    }

                    columns.RelativeColumn(3);
                    columns.RelativeColumn(3);
                    if (showsTags)
                    {
                        columns.RelativeColumn(3);
                    }
                });

                HeaderCell(table, "ПІБ");
                if (!senior)
                {
                    HeaderCell(table, "Гурток");
                }

                HeaderCell(table, LevelLabel);
                HeaderCell(table, PhoneLabel);
                if (showsTags)
                {
                    HeaderCell(table, TagsLabel);
                }

                foreach (var member in members)
                {
                    BodyCell(table, member.FullName);
                    if (!senior)
                    {
                        BodyCell(table, member.GroupName ?? "-");
                    }

                    BodyCell(table, KurinReportRules.PlastLevel(member.LatestPlastLevel, member.IsPlastunka));
                    BodyCell(table, member.PhoneNumber);
                    if (showsTags)
                    {
                        BodyCell(table, FormatList(member.Tags));
                    }
                }
            });
        });
    }

    /// <summary>
    /// Кадра виховників. Замість власного гуртка — закріплення: виховника членство ставить у курінь
    /// і зазвичай у жоден гурток, тож та колонка в них порожня.
    /// </summary>
    private static void ComposeStaffSection(IContainer container, IReadOnlyList<KurinReportMemberModel> members, bool showsTags)
    {
        container.Column(column =>
        {
            column.Spacing(6);
            column.Item().Element(item => SectionHeader(item, "Впорядники"));

            if (members.Count == 0)
            {
                column.Item().Text("Кадри виховників немає.").FontColor(Colors.Grey.Darken1);
                return;
            }

            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(4);
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(3);
                    if (showsTags)
                    {
                        columns.RelativeColumn(3);
                    }
                });

                HeaderCell(table, "ПІБ");
                HeaderCell(table, "Гурток (закріплення)");
                HeaderCell(table, "Пошта");
                HeaderCell(table, PhoneLabel);
                HeaderCell(table, "Діловодство");
                if (showsTags)
                {
                    HeaderCell(table, TagsLabel);
                }

                foreach (var member in members)
                {
                    BodyCell(table, member.FullName);
                    BodyCell(table, FormatList(member.MentoredGroupNames));
                    BodyCell(table, member.Email);
                    BodyCell(table, member.PhoneNumber);
                    BodyCell(table, FormatList(CurrentOffices(member)));
                    if (showsTags)
                    {
                        BodyCell(table, FormatList(member.Tags));
                    }
                }
            });
        });
    }

    private static void ComposeLevelTally(IContainer container, IReadOnlyList<KurinReportLevelCountModel> rows, bool senior)
    {
        container.Column(column =>
        {
            column.Spacing(6);
            column.Item().Element(item => SectionHeader(item, "Чисельність за ступенями"));
            column.Item().Text((senior ? "Члени" : "Юнацтво") + " куреня. Кожен рахується раз — за ступенем, який має зараз.")
                .FontSize(8)
                .FontColor(Colors.Grey.Darken1);

            if (rows.Count == 0)
            {
                column.Item().Text("Рахувати немає кого.").FontColor(Colors.Grey.Darken1);
                return;
            }

            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(4);
                    columns.RelativeColumn(1);
                });

                HeaderCell(table, LevelLabel);
                HeaderCell(table, "Кількість");

                foreach (var row in rows)
                {
                    BodyCell(table, row.Label);
                    BodyCell(table, row.Count.ToString(CultureInfo.InvariantCulture));
                }
            });
        });
    }

    private static void ComposeGroupMembersTable(IContainer container, IReadOnlyList<KurinReportGroupMemberModel> members)
    {
        container.Column(column =>
        {
            column.Spacing(6);
            column.Item().Element(item => SectionHeader(item, "Учасники гуртка"));

            if (members.Count == 0)
            {
                column.Item().Text("Учасників немає.").FontColor(Colors.Grey.Darken1);
                return;
            }

            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(2);
                });

                HeaderCell(table, "ПІБ");
                HeaderCell(table, "Пошта");
                HeaderCell(table, PhoneLabel);
                HeaderCell(table, LevelLabel);

                foreach (var member in members)
                {
                    BodyCell(table, member.FullName);
                    BodyCell(table, member.Email);
                    BodyCell(table, member.PhoneNumber ?? "-");
                    BodyCell(table, KurinReportRules.PlastLevel(member.LatestPlastLevel, member.IsPlastunka));
                }
            });
        });
    }
}

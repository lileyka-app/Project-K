using System.Globalization;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Rules.KurinModule;
using ProjectK.Common.Rules.Shared;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using ProjectK.Common.Models.KurinModule;

namespace ProjectK.Infrastructure.Integrations.Reports;

public sealed class KurinReportPdfRenderer : IKurinReportPdfRenderer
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
                column.Item().Element(container => ComposeLeadershipHistory(container, member));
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

        facts.Add((LevelLabel, KurinReportRules.PlastLevel(member.LatestPlastLevel)));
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

    /// <summary>The kurin's plaque; a підготовчий курінь has no number yet, so its plaque is blank.</summary>
    /// <summary>«Курінь #47»; a senior kurin by its own name, else its гілки.</summary>
    private static string Title(KurinReportKurinModel kurin)
        => kurin.IsSenior
            ? kurin.NamedAfter ?? kurin.SeniorBranches!
            : kurin.Number is int number ? $"Курінь #{number}" : "Підготовчий курінь";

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

                    BodyCell(table, KurinReportRules.PlastLevel(member.LatestPlastLevel));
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
                    BodyCell(table, KurinReportRules.PlastLevel(member.LatestPlastLevel));
                }
            });
        });
    }

    // One line per проба: its state and who signed it. The signed points are not listed — the звіт
    // is a summary, and a проба in progress would otherwise fill a page with its точки.
    private static void ComposeProbeState(IContainer container, KurinReportMemberModel member)
    {
        container.Column(column =>
        {
            column.Spacing(5);
            column.Item().Element(item => SectionHeader(item, "Стан проби"));

            if (member.Probes.Count == 0)
            {
                column.Item().Text("Прогрес проб не зафіксовано.").FontColor(Colors.Grey.Darken1);
                return;
            }

            foreach (var probe in member.Probes)
            {
                column.Item().Text($"{probe.ProbeTitle}: {probe.StatusLabel}; підписав: {probe.CompletedByName ?? "-"}; підтвердив: {probe.VerifiedByName ?? "-"}");
            }
        });
    }

    private static void ComposeBadges(IContainer container, KurinReportMemberModel member)
    {
        container.Column(column =>
        {
            column.Spacing(5);
            column.Item().Element(item => SectionHeader(item, "Підтверджені вмілості"));

            if (member.ConfirmedBadges.Count == 0)
            {
                column.Item().Text("Підтверджених вмілостей немає.").FontColor(Colors.Grey.Darken1);
                return;
            }

            foreach (var badge in member.ConfirmedBadges)
            {
                column.Item().Text($"{badge.BadgeTitle}: {badge.StatusLabel}; підтвердив: {badge.ReviewedByName ?? "-"} ({badge.ReviewedByRole ?? "-"})");
            }
        });
    }

    private static void ComposeWarningsAndAwards(IContainer container, KurinReportMemberModel member, TimeZoneInfo zone, bool withAwards)
    {
        container.Column(column =>
        {
            column.Spacing(5);
            column.Item().Element(item => SectionHeader(item, withAwards ? "Перестороги та відзначення" : "Перестороги"));

            if (member.ActiveWarnings.Count == 0)
            {
                column.Item().Text("Активних пересторог немає.").FontColor(Colors.Grey.Darken1);
            }
            else
            {
                foreach (var warning in member.ActiveWarnings)
                {
                    column.Item().Text($"{warning.LevelLabel}: {ReportClockRules.Format(warning.IssuedAtUtc, zone)} - {ReportClockRules.Format(warning.ExpiresAtUtc, zone)}");
                }
            }

            if (!withAwards)
            {
                return;
            }

            if (member.Awards.Count == 0)
            {
                column.Item().Text("Відзначень немає.").FontColor(Colors.Grey.Darken1);
            }
            else
            {
                foreach (var award in member.Awards)
                {
                    column.Item().Text($"{award.LevelLabel}: {ReportClockRules.Format(award.DateAcquired, zone)}; {award.StatusLabel}; {award.Note ?? "-"}");
                }
            }
        });
    }

    private static void ComposeLeadershipHistory(IContainer container, KurinReportMemberModel member)
    {
        container.Column(column =>
        {
            column.Spacing(5);
            column.Item().Element(item => SectionHeader(item, "Історія діловодств"));

            if (member.LeadershipHistory.Count == 0)
            {
                column.Item().Text("Історії діловодств немає.").FontColor(Colors.Grey.Darken1);
                return;
            }

            foreach (var history in member.LeadershipHistory)
            {
                column.Item().Text(OfficeLine(history));
            }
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

    /// <summary>
    /// Один рядок історії: «КВ/Впорядник, 2026-09-10 — дотепер», з гуртком, коли він щось звужує.
    /// Порожній сегмент не друкується — «КВ/Впорядник; -; …» читалося як загублене поле.
    /// </summary>
    private static string OfficeLine(KurinReportLeadershipHistoryModel history)
    {
        var office = string.IsNullOrWhiteSpace(history.ScopeName)
            ? $"{history.TypeLabel}/{history.RoleLabel}"
            : $"{history.TypeLabel}/{history.RoleLabel}, {history.ScopeName}";

        var until = history.EndDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "дотепер";
        return $"{office}: {history.StartDate:yyyy-MM-dd} - {until}";
    }

    /// <summary>
    /// Діловодство, яке людина веде зараз **у цьому курені**, названо словами. Раніше тут стояли
    /// системні ролі — той самий рядок, що всередині токена: «KV.Vykhovnyk, Member». Провід читає
    /// звіт, а не мапу прав.
    /// <para>
    /// Курінь уже врахований: <c>LeadershipHistory</c> звіту звужена до нього при збиранні.
    /// </para>
    /// </summary>
    private static IReadOnlyCollection<string> CurrentOffices(KurinReportMemberModel member)
        => member.LeadershipHistory
            .Where(history => history.EndDate is null)
            .Select(history => history.RoleLabel)
            .Distinct(StringComparer.CurrentCulture)
            .ToArray();

    private static string FormatList(IReadOnlyCollection<string> values)
        => values.Count == 0 ? "-" : string.Join(", ", values);


}

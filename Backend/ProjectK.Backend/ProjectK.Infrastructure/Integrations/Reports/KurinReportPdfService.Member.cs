using System.Globalization;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Rules.KurinModule;
using ProjectK.Common.Rules.Shared;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ProjectK.Infrastructure.Integrations.Reports;

/// <summary>A person's page sections: probes, badges, warnings and awards, and their history of offices.</summary>
public sealed partial class KurinReportPdfService
{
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

    private static void ComposeOffices(IContainer container, KurinReportMemberModel member)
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

    /// <summary>
    /// Один рядок історії: «КВ/Впорядник, 2026-09-10 — дотепер», з гуртком, коли він щось звужує.
    /// Порожній сегмент не друкується — «КВ/Впорядник; -; …» читалося як загублене поле.
    /// </summary>
    private static string OfficeLine(KurinReportOfficeModel history)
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

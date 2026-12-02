using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProjectK.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Gives every kurin that has no event group yet the three a new kurin starts with
    /// (<c>AgendaCategoryTemplateRules</c>: Сходини, Заходи, Табори). A kurin with any group of its own,
    /// archived or not, is left as it is. The values are copied here on purpose: the rule may change
    /// later, and this backfill must not.
    /// </summary>
    public partial class AddAgendaCategoryTemplates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                INSERT INTO AgendaCategories (
                    AgendaCategoryKey, KurinKey, Name, ColorHex, Icon, Capacity, WaitlistEnabled, DefaultDescription,
                    RsvpRequired, DefaultDurationMinutes, ReminderLeadMinutes, IsArchived, IsKurinSchedule, CreatedDate, UpdatedDate)
                SELECT NEWID(), k.KurinKey, t.Name, t.ColorHex, t.Icon, t.Capacity, t.WaitlistEnabled, t.DefaultDescription,
                    t.RsvpRequired, t.DefaultDurationMinutes, t.ReminderLeadMinutes, 0, t.IsKurinSchedule, SYSUTCDATETIME(), SYSUTCDATETIME()
                FROM Kurins k
                CROSS JOIN (VALUES
                    (N'Сходини', N'#2F855A', N'pi pi-users', CAST(NULL AS int), CAST(0 AS bit), CAST(NULL AS nvarchar(2000)), CAST(0 AS bit), 120, 60, CAST(1 AS bit)),
                    (N'Заходи', N'#2B6CB0', N'pi pi-flag', NULL, 0, NULL, 1, 180, 120, 0),
                    (N'Табори', N'#B7791F', N'pi pi-sun', 30, 1, N'Що взяти: спальник, каремат, посуд, документи, гроші на дорогу.', 1, NULL, 1440, 0)
                ) AS t (Name, ColorHex, Icon, Capacity, WaitlistEnabled, DefaultDescription, RsvpRequired, DefaultDurationMinutes, ReminderLeadMinutes, IsKurinSchedule)
                WHERE NOT EXISTS (SELECT 1 FROM AgendaCategories c WHERE c.KurinKey = k.KurinKey);
                """);
        }

        /// <summary>Nothing to undo: by now the groups may carry events and the kurin's own changes.</summary>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}

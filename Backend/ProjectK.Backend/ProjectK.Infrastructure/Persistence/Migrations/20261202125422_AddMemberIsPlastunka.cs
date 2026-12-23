using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProjectK.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// The card keeps the person's sex: a member is a пластунка when any of her ступені says so. A person
    /// with no ступінь marked comes in as a пластун.
    /// </summary>
    public partial class AddMemberIsPlastunka : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF COL_LENGTH('Members', 'IsPlastunka') IS NULL
                    ALTER TABLE [Members] ADD [IsPlastunka] bit NOT NULL
                        CONSTRAINT [DF_Members_IsPlastunka] DEFAULT CAST(0 AS bit);
                """);

            migrationBuilder.Sql("""
                UPDATE Members SET IsPlastunka = 1
                WHERE EXISTS (SELECT 1 FROM PlastLevelHistories h WHERE h.MemberKey = Members.MemberKey AND h.IsPlastunka = 1);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF OBJECT_ID('DF_Members_IsPlastunka', 'D') IS NOT NULL
                    ALTER TABLE [Members] DROP CONSTRAINT [DF_Members_IsPlastunka];
                IF COL_LENGTH('Members', 'IsPlastunka') IS NOT NULL
                    ALTER TABLE [Members] DROP COLUMN [IsPlastunka];
                """);
        }
    }
}

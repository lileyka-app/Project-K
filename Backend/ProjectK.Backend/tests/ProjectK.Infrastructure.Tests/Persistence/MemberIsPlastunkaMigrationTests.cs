using Microsoft.EntityFrameworkCore.Migrations.Operations;
using ProjectK.Infrastructure.Persistence.Migrations;

namespace ProjectK.Infrastructure.Tests.Persistence;

/// <summary>
/// The card's own sex arrives on members whose only marker so far was each ступінь: a member with any
/// ступінь of a пластунка becomes one, and the migration survives running twice.
/// </summary>
public class MemberIsPlastunkaMigrationTests
{
    private static List<string> UpSql() =>
        new AddMemberIsPlastunka().UpOperations.OfType<SqlOperation>().Select(op => op.Sql).ToList();

    [Fact]
    public void Up_AddsTheColumnGuarded_AsAPlastunByDefault()
    {
        var add = Assert.Single(UpSql(), sql => sql.Contains("ADD [IsPlastunka]", StringComparison.Ordinal));

        Assert.StartsWith("IF COL_LENGTH('Members', 'IsPlastunka') IS NULL", add.Trim(), StringComparison.Ordinal);
        Assert.Contains("DEFAULT CAST(0 AS bit)", add, StringComparison.Ordinal);
    }

    [Fact]
    public void Up_MarksEveryoneWithAPlastunkaLevel()
    {
        var backfill = Assert.Single(UpSql(), sql => sql.Contains("UPDATE Members", StringComparison.Ordinal));

        Assert.Contains("SET IsPlastunka = 1", backfill, StringComparison.Ordinal);
        Assert.Contains(
            "EXISTS (SELECT 1 FROM PlastLevelHistories h WHERE h.MemberKey = Members.MemberKey AND h.IsPlastunka = 1)",
            backfill,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Down_GuardsTheDrop()
    {
        var down = Assert.Single(new AddMemberIsPlastunka().DownOperations.OfType<SqlOperation>()).Sql;

        Assert.Contains("IF COL_LENGTH('Members', 'IsPlastunka') IS NOT NULL", down, StringComparison.Ordinal);
    }
}

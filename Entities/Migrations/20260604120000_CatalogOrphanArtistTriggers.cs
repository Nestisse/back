using Entities.Triggers;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Entities.Migrations;

/// <inheritdoc />
public partial class CatalogOrphanArtistTriggers : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        foreach (var sql in CatalogOrphanArtistTriggerSql.PostgreSqlUp)
        {
            migrationBuilder.Sql(sql);
        }
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        foreach (var sql in CatalogOrphanArtistTriggerSql.PostgreSqlDown)
        {
            migrationBuilder.Sql(sql);
        }
    }
}

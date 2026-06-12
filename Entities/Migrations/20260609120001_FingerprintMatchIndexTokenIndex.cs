using Entities.Triggers;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Entities.Migrations;

/// <inheritdoc />
public partial class FingerprintMatchIndexTokenIndex : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(FingerprintMatchIndexTriggerSql.CreateTokenIndexSql);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(FingerprintMatchIndexTriggerSql.DropTokenIndexSql);
    }
}

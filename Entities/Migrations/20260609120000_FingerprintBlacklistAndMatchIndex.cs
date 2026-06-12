using System;
using Entities.Triggers;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Entities.Migrations;

/// <inheritdoc />
public partial class FingerprintBlacklistAndMatchIndex : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "BlacklistedTokens",
            columns: table => new
            {
                Token = table.Column<long>(type: "bigint", nullable: false),
                DetectedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                MusicCount = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BlacklistedTokens", x => x.Token);
            });

        // PK only: bulk backfill runs before FK + secondary index (see trigger SQL).
        migrationBuilder.CreateTable(
            name: "FingerprintMatchIndex",
            columns: table => new
            {
                MusicId = table.Column<int>(type: "integer", nullable: false),
                Token = table.Column<long>(type: "bigint", nullable: false),
                AnchorTime = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FingerprintMatchIndex", x => new { x.MusicId, x.Token, x.AnchorTime });
            });

        foreach (var sql in FingerprintMatchIndexTriggerSql.PostgreSqlUp)
        {
            migrationBuilder.Sql(sql);
        }
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        foreach (var sql in FingerprintMatchIndexTriggerSql.PostgreSqlDown)
        {
            migrationBuilder.Sql(sql);
        }

        migrationBuilder.DropTable(
            name: "FingerprintMatchIndex");

        migrationBuilder.DropTable(
            name: "BlacklistedTokens");
    }
}

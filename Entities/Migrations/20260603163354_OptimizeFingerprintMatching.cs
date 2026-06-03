using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Entities.Migrations
{
    /// <inheritdoc />
    public partial class OptimizeFingerprintMatching : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Fingerprints_Token",
                table: "Fingerprints");

            migrationBuilder.CreateIndex(
                name: "IX_Fingerprints_Token",
                table: "Fingerprints",
                column: "Token")
                .Annotation("Npgsql:IndexInclude", new[] { "MusicId", "AnchorTime" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Fingerprints_Token",
                table: "Fingerprints");

            migrationBuilder.CreateIndex(
                name: "IX_Fingerprints_Token",
                table: "Fingerprints",
                column: "Token");
        }
    }
}

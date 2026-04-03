using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Entities.Migrations
{
    /// <inheritdoc />
    public partial class NewPrimaryKeyFingerprints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_Fingerprints",
                table: "Fingerprints");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Fingerprints",
                table: "Fingerprints",
                columns: new[] { "Token", "MusicId", "AnchorTime" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_Fingerprints",
                table: "Fingerprints");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Fingerprints",
                table: "Fingerprints",
                columns: new[] { "Token", "AnchorTime" });
        }
    }
}

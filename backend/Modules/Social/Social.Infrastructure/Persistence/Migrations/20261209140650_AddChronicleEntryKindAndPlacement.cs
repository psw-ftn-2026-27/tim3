using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Social.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddChronicleEntryKindAndPlacement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Kind",
                schema: "social",
                table: "ChronicleEntries",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValueSql: "'Outing'");

            migrationBuilder.AddColumn<string>(
                name: "Placement",
                schema: "social",
                table: "ChronicleEntries",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Kind",
                schema: "social",
                table: "ChronicleEntries");

            migrationBuilder.DropColumn(
                name: "Placement",
                schema: "social",
                table: "ChronicleEntries");
        }
    }
}

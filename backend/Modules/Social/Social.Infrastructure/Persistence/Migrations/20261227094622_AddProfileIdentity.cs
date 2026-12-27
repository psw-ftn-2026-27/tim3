using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Social.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProfileIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AvatarUrl",
                schema: "social",
                table: "Profiles",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Bio",
                schema: "social",
                table: "Profiles",
                type: "character varying(280)",
                maxLength: 280,
                nullable: false,
                defaultValueSql: "''");

            migrationBuilder.AddColumn<string>(
                name: "BioVisibility",
                schema: "social",
                table: "Profiles",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValueSql: "'Everyone'");

            migrationBuilder.AddColumn<string>(
                name: "ReadinessStatus",
                schema: "social",
                table: "Profiles",
                type: "character varying(80)",
                maxLength: 80,
                nullable: false,
                defaultValueSql: "''");

            migrationBuilder.AddColumn<string>(
                name: "ReadinessStatusVisibility",
                schema: "social",
                table: "Profiles",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValueSql: "'Everyone'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AvatarUrl",
                schema: "social",
                table: "Profiles");

            migrationBuilder.DropColumn(
                name: "Bio",
                schema: "social",
                table: "Profiles");

            migrationBuilder.DropColumn(
                name: "BioVisibility",
                schema: "social",
                table: "Profiles");

            migrationBuilder.DropColumn(
                name: "ReadinessStatus",
                schema: "social",
                table: "Profiles");

            migrationBuilder.DropColumn(
                name: "ReadinessStatusVisibility",
                schema: "social",
                table: "Profiles");
        }
    }
}

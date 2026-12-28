using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Social.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProfileEarnedVisibilities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AchievementsVisibility",
                schema: "social",
                table: "Profiles",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValueSql: "'Everyone'");

            migrationBuilder.AddColumn<string>(
                name: "CompletedToursVisibility",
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
                name: "AchievementsVisibility",
                schema: "social",
                table: "Profiles");

            migrationBuilder.DropColumn(
                name: "CompletedToursVisibility",
                schema: "social",
                table: "Profiles");
        }
    }
}

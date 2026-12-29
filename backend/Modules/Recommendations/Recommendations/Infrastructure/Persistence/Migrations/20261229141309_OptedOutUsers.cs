using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Recommendations.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OptedOutUsers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "HasOptedOut",
                schema: "recommendations",
                table: "RecommendationPreferences",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HasOptedOut",
                schema: "recommendations",
                table: "RecommendationPreferences");
        }
    }
}

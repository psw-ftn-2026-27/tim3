using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Recommendations.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DismissedTours : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<List<Guid>>(
                name: "DismissedTourIds",
                schema: "recommendations",
                table: "RecommendationPreferences",
                type: "uuid[]",
                nullable: false,
                defaultValueSql: "'{}'::uuid[]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DismissedTourIds",
                schema: "recommendations",
                table: "RecommendationPreferences");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Social.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddChronicleEntryOutingId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "OutingId",
                schema: "social",
                table: "ChronicleEntries",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChronicleEntries_OutingId",
                schema: "social",
                table: "ChronicleEntries",
                column: "OutingId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ChronicleEntries_OutingId",
                schema: "social",
                table: "ChronicleEntries");

            migrationBuilder.DropColumn(
                name: "OutingId",
                schema: "social",
                table: "ChronicleEntries");
        }
    }
}

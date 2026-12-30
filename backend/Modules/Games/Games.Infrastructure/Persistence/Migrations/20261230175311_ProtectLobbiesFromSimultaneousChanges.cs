using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProtectLobbiesFromSimultaneousChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LobbyMembers_ExplorerId",
                schema: "games",
                table: "LobbyMembers");

            migrationBuilder.DropIndex(
                name: "IX_Lobbies_CompetitionId_OpenedAt",
                schema: "games",
                table: "Lobbies");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "games",
                table: "LobbyTeams",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<int>(
                name: "JoinNumber",
                schema: "games",
                table: "LobbyMembers",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Number",
                schema: "games",
                table: "Lobbies",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<long>(
                name: "Revision",
                schema: "games",
                table: "Lobbies",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.CreateIndex(
                name: "IX_LobbyMembers_ExplorerId_JoinNumber",
                schema: "games",
                table: "LobbyMembers",
                columns: new[] { "ExplorerId", "JoinNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Lobbies_CompetitionId_Number",
                schema: "games",
                table: "Lobbies",
                columns: new[] { "CompetitionId", "Number" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LobbyMembers_ExplorerId_JoinNumber",
                schema: "games",
                table: "LobbyMembers");

            migrationBuilder.DropIndex(
                name: "IX_Lobbies_CompetitionId_Number",
                schema: "games",
                table: "Lobbies");

            migrationBuilder.DropColumn(
                name: "JoinNumber",
                schema: "games",
                table: "LobbyMembers");

            migrationBuilder.DropColumn(
                name: "Number",
                schema: "games",
                table: "Lobbies");

            migrationBuilder.DropColumn(
                name: "Revision",
                schema: "games",
                table: "Lobbies");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "games",
                table: "LobbyTeams",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200);

            migrationBuilder.CreateIndex(
                name: "IX_LobbyMembers_ExplorerId",
                schema: "games",
                table: "LobbyMembers",
                column: "ExplorerId");

            migrationBuilder.CreateIndex(
                name: "IX_Lobbies_CompetitionId_OpenedAt",
                schema: "games",
                table: "Lobbies",
                columns: new[] { "CompetitionId", "OpenedAt" });
        }
    }
}

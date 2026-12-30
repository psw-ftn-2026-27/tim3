using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLobbies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Lobbies",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompetitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    OpenedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    OpenedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    HostId = table.Column<Guid>(type: "uuid", nullable: false),
                    CountdownStartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ClosedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    MaxParticipants = table.Column<int>(type: "integer", nullable: false),
                    MaxTeamSize = table.Column<int>(type: "integer", nullable: true),
                    MinTeamSize = table.Column<int>(type: "integer", nullable: true),
                    MaxDuration = table.Column<TimeSpan>(type: "interval", nullable: false),
                    Revision = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Lobbies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LobbyMembers",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ExplorerId = table.Column<Guid>(type: "uuid", nullable: false),
                    JoinedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    JoinNumber = table.Column<int>(type: "integer", nullable: false),
                    TeamId = table.Column<Guid>(type: "uuid", nullable: true),
                    LobbyId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LobbyMembers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LobbyMembers_Lobbies_LobbyId",
                        column: x => x.LobbyId,
                        principalSchema: "games",
                        principalTable: "Lobbies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LobbyTeams",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    LobbyId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LobbyTeams", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LobbyTeams_Lobbies_LobbyId",
                        column: x => x.LobbyId,
                        principalSchema: "games",
                        principalTable: "Lobbies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Lobbies_CompetitionId_Number",
                schema: "games",
                table: "Lobbies",
                columns: new[] { "CompetitionId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Lobbies_OpenedBy_OpenedAt",
                schema: "games",
                table: "Lobbies",
                columns: new[] { "OpenedBy", "OpenedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_LobbyMembers_ExplorerId_JoinNumber",
                schema: "games",
                table: "LobbyMembers",
                columns: new[] { "ExplorerId", "JoinNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LobbyMembers_LobbyId",
                schema: "games",
                table: "LobbyMembers",
                column: "LobbyId");

            migrationBuilder.CreateIndex(
                name: "IX_LobbyTeams_LobbyId",
                schema: "games",
                table: "LobbyTeams",
                column: "LobbyId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LobbyMembers",
                schema: "games");

            migrationBuilder.DropTable(
                name: "LobbyTeams",
                schema: "games");

            migrationBuilder.DropTable(
                name: "Lobbies",
                schema: "games");
        }
    }
}

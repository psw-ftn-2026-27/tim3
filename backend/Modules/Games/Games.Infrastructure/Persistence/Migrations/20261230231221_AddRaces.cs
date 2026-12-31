using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRaces : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_QuizParticipations_QuizId_ExplorerId",
                schema: "games",
                table: "QuizParticipations");

            migrationBuilder.DropIndex(
                name: "IX_LocationChallengeParticipations_ExplorerId_LocationChalleng~",
                schema: "games",
                table: "LocationChallengeParticipations");

            migrationBuilder.AddColumn<Guid>(
                name: "TeamId",
                schema: "games",
                table: "SocialChallengeExecutions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "LobbyId",
                schema: "games",
                table: "QuizParticipations",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "LobbyId",
                schema: "games",
                table: "LocationChallengeParticipations",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "GameEndsAt",
                schema: "games",
                table: "Lobbies",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Races",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LobbyId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    MaxDuration = table.Column<TimeSpan>(type: "interval", nullable: false),
                    ClosedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ChallengeIds = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    Revision = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Races", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RaceParticipants",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TeamId = table.Column<Guid>(type: "uuid", nullable: true),
                    FinishedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Place = table.Column<int>(type: "integer", nullable: true),
                    SolvedChallengeIds = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    RaceId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RaceParticipants", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RaceParticipants_Races_RaceId",
                        column: x => x.RaceId,
                        principalSchema: "games",
                        principalTable: "Races",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RaceMembers",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ExplorerId = table.Column<Guid>(type: "uuid", nullable: false),
                    AbandonedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ExperienceGained = table.Column<int>(type: "integer", nullable: true),
                    RaceParticipantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RaceMembers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RaceMembers_RaceParticipants_RaceParticipantId",
                        column: x => x.RaceParticipantId,
                        principalSchema: "games",
                        principalTable: "RaceParticipants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_QuizParticipations_QuizId_ExplorerId",
                schema: "games",
                table: "QuizParticipations",
                columns: new[] { "QuizId", "ExplorerId" },
                unique: true,
                filter: "\"LobbyId\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_QuizParticipations_QuizId_ExplorerId_LobbyId",
                schema: "games",
                table: "QuizParticipations",
                columns: new[] { "QuizId", "ExplorerId", "LobbyId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LocationChallengeParticipations_ExplorerId_LocationChallen~1",
                schema: "games",
                table: "LocationChallengeParticipations",
                columns: new[] { "ExplorerId", "LocationChallengeId", "LobbyId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LocationChallengeParticipations_ExplorerId_LocationChalleng~",
                schema: "games",
                table: "LocationChallengeParticipations",
                columns: new[] { "ExplorerId", "LocationChallengeId" },
                unique: true,
                filter: "\"LobbyId\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_RaceMembers_ExplorerId",
                schema: "games",
                table: "RaceMembers",
                column: "ExplorerId");

            migrationBuilder.CreateIndex(
                name: "IX_RaceMembers_RaceParticipantId",
                schema: "games",
                table: "RaceMembers",
                column: "RaceParticipantId");

            migrationBuilder.CreateIndex(
                name: "IX_RaceParticipants_RaceId",
                schema: "games",
                table: "RaceParticipants",
                column: "RaceId");

            migrationBuilder.CreateIndex(
                name: "IX_Races_LobbyId",
                schema: "games",
                table: "Races",
                column: "LobbyId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RaceMembers",
                schema: "games");

            migrationBuilder.DropTable(
                name: "RaceParticipants",
                schema: "games");

            migrationBuilder.DropTable(
                name: "Races",
                schema: "games");

            migrationBuilder.DropIndex(
                name: "IX_QuizParticipations_QuizId_ExplorerId",
                schema: "games",
                table: "QuizParticipations");

            migrationBuilder.DropIndex(
                name: "IX_QuizParticipations_QuizId_ExplorerId_LobbyId",
                schema: "games",
                table: "QuizParticipations");

            migrationBuilder.DropIndex(
                name: "IX_LocationChallengeParticipations_ExplorerId_LocationChallen~1",
                schema: "games",
                table: "LocationChallengeParticipations");

            migrationBuilder.DropIndex(
                name: "IX_LocationChallengeParticipations_ExplorerId_LocationChalleng~",
                schema: "games",
                table: "LocationChallengeParticipations");

            migrationBuilder.DropColumn(
                name: "TeamId",
                schema: "games",
                table: "SocialChallengeExecutions");

            migrationBuilder.DropColumn(
                name: "LobbyId",
                schema: "games",
                table: "QuizParticipations");

            migrationBuilder.DropColumn(
                name: "LobbyId",
                schema: "games",
                table: "LocationChallengeParticipations");

            migrationBuilder.DropColumn(
                name: "GameEndsAt",
                schema: "games",
                table: "Lobbies");

            migrationBuilder.CreateIndex(
                name: "IX_QuizParticipations_QuizId_ExplorerId",
                schema: "games",
                table: "QuizParticipations",
                columns: new[] { "QuizId", "ExplorerId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LocationChallengeParticipations_ExplorerId_LocationChalleng~",
                schema: "games",
                table: "LocationChallengeParticipations",
                columns: new[] { "ExplorerId", "LocationChallengeId" },
                unique: true);
        }
    }
}

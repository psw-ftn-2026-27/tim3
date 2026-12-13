using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddThematicChallengeParticipation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "StartedBy",
                schema: "games",
                table: "SocialChallengeExecutions",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "ThematicChallengeParticipations",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ExplorerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ThematicChallengeId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActiveChallengeId = table.Column<Guid>(type: "uuid", nullable: true),
                    SolvedChallengeIds = table.Column<Guid[]>(type: "uuid[]", nullable: false, defaultValueSql: "'{}'::uuid[]"),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    SolvedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ExperienceGained = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThematicChallengeParticipations", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ThematicChallengeParticipations_ExplorerId_ThematicChalleng~",
                schema: "games",
                table: "ThematicChallengeParticipations",
                columns: new[] { "ExplorerId", "ThematicChallengeId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ThematicChallengeParticipations",
                schema: "games");

            migrationBuilder.DropColumn(
                name: "StartedBy",
                schema: "games",
                table: "SocialChallengeExecutions");
        }
    }
}

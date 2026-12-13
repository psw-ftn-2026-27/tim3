using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddThematicChallenges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ThematicChallengeId",
                schema: "games",
                table: "SocialChallenges",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ThematicChallengeId",
                schema: "games",
                table: "Quizzes",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ThematicChallengeId",
                schema: "games",
                table: "LocationChallenges",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ThematicChallenges",
                schema: "games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    Place_Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Place_Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Image = table.Column<string>(type: "text", nullable: true),
                    ExperienceGained = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThematicChallenges", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ThematicChallenges",
                schema: "games");

            migrationBuilder.DropColumn(
                name: "ThematicChallengeId",
                schema: "games",
                table: "SocialChallenges");

            migrationBuilder.DropColumn(
                name: "ThematicChallengeId",
                schema: "games",
                table: "Quizzes");

            migrationBuilder.DropColumn(
                name: "ThematicChallengeId",
                schema: "games",
                table: "LocationChallenges");
        }
    }
}

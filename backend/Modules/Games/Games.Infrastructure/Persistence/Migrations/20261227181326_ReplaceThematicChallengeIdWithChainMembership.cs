using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Games.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceThematicChallengeIdWithChainMembership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ThematicChallengeId",
                schema: "games",
                table: "SocialChallenges",
                newName: "ChainMembership_ChainId");

            migrationBuilder.RenameColumn(
                name: "ThematicChallengeId",
                schema: "games",
                table: "Quizzes",
                newName: "ChainMembership_ChainId");

            migrationBuilder.RenameColumn(
                name: "ThematicChallengeId",
                schema: "games",
                table: "LocationChallenges",
                newName: "ChainMembership_ChainId");

            migrationBuilder.AddColumn<string>(
                name: "ChainMembership_Kind",
                schema: "games",
                table: "SocialChallenges",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ChainMembership_Kind",
                schema: "games",
                table: "Quizzes",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ChainMembership_Kind",
                schema: "games",
                table: "LocationChallenges",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            // Until now a challenge could belong only to the chain of a thematic challenge.
            migrationBuilder.Sql("""UPDATE games."SocialChallenges" SET "ChainMembership_Kind" = 'ThematicChallenge' WHERE "ChainMembership_ChainId" IS NOT NULL;""");
            migrationBuilder.Sql("""UPDATE games."Quizzes" SET "ChainMembership_Kind" = 'ThematicChallenge' WHERE "ChainMembership_ChainId" IS NOT NULL;""");
            migrationBuilder.Sql("""UPDATE games."LocationChallenges" SET "ChainMembership_Kind" = 'ThematicChallenge' WHERE "ChainMembership_ChainId" IS NOT NULL;""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The old column holds only thematic challenge IDs, so a challenge from a competition stays without a chain.
            migrationBuilder.Sql("""UPDATE games."SocialChallenges" SET "ChainMembership_ChainId" = NULL WHERE "ChainMembership_Kind" <> 'ThematicChallenge';""");
            migrationBuilder.Sql("""UPDATE games."Quizzes" SET "ChainMembership_ChainId" = NULL WHERE "ChainMembership_Kind" <> 'ThematicChallenge';""");
            migrationBuilder.Sql("""UPDATE games."LocationChallenges" SET "ChainMembership_ChainId" = NULL WHERE "ChainMembership_Kind" <> 'ThematicChallenge';""");

            migrationBuilder.DropColumn(
                name: "ChainMembership_Kind",
                schema: "games",
                table: "SocialChallenges");

            migrationBuilder.DropColumn(
                name: "ChainMembership_Kind",
                schema: "games",
                table: "Quizzes");

            migrationBuilder.DropColumn(
                name: "ChainMembership_Kind",
                schema: "games",
                table: "LocationChallenges");

            migrationBuilder.RenameColumn(
                name: "ChainMembership_ChainId",
                schema: "games",
                table: "SocialChallenges",
                newName: "ThematicChallengeId");

            migrationBuilder.RenameColumn(
                name: "ChainMembership_ChainId",
                schema: "games",
                table: "Quizzes",
                newName: "ThematicChallengeId");

            migrationBuilder.RenameColumn(
                name: "ChainMembership_ChainId",
                schema: "games",
                table: "LocationChallenges",
                newName: "ThematicChallengeId");
        }
    }
}

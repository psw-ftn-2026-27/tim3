using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Payment.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RaspodelaEpicUplate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PayoutId",
                schema: "payment",
                table: "WalletTransactions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PaidOutAt",
                schema: "payment",
                table: "SubscriptionPeriods",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SubscriptionPayouts",
                schema: "payment",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SubscriptionId = table.Column<Guid>(type: "uuid", nullable: false),
                    BuyerId = table.Column<Guid>(type: "uuid", nullable: false),
                    PeriodStartsAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PeriodEndsAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PaidInEc = table.Column<int>(type: "integer", nullable: false),
                    PlatformShareInEc = table.Column<int>(type: "integer", nullable: false),
                    PaidOutAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubscriptionPayouts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PayoutShares",
                schema: "payment",
                columns: table => new
                {
                    TourId = table.Column<Guid>(type: "uuid", nullable: false),
                    PayoutId = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorId = table.Column<Guid>(type: "uuid", nullable: false),
                    AmountInEc = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayoutShares", x => new { x.PayoutId, x.TourId });
                    table.ForeignKey(
                        name: "FK_PayoutShares_SubscriptionPayouts_PayoutId",
                        column: x => x.PayoutId,
                        principalSchema: "payment",
                        principalTable: "SubscriptionPayouts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SubscriptionPayouts_SubscriptionId_PeriodStartsAt",
                schema: "payment",
                table: "SubscriptionPayouts",
                columns: new[] { "SubscriptionId", "PeriodStartsAt" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PayoutShares",
                schema: "payment");

            migrationBuilder.DropTable(
                name: "SubscriptionPayouts",
                schema: "payment");

            migrationBuilder.DropColumn(
                name: "PayoutId",
                schema: "payment",
                table: "WalletTransactions");

            migrationBuilder.DropColumn(
                name: "PaidOutAt",
                schema: "payment",
                table: "SubscriptionPeriods");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Payment.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Pretplata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SubscriptionDiscountInEc",
                schema: "payment",
                table: "WalletTransactions",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "SubscriptionTier",
                schema: "payment",
                table: "WalletTransactions",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SubscriptionPrices",
                schema: "payment",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RareInEc = table.Column<int>(type: "integer", nullable: false),
                    EpicInEc = table.Column<int>(type: "integer", nullable: false),
                    Revision = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubscriptionPrices", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Subscriptions",
                schema: "payment",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BuyerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    RenewsAs = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    Revision = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Subscriptions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SubscriptionPeriods",
                schema: "payment",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Tier = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Term_StartsAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Term_EndsAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PaidInEc = table.Column<int>(type: "integer", nullable: false),
                    SubscriptionId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubscriptionPeriods", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SubscriptionPeriods_Subscriptions_SubscriptionId",
                        column: x => x.SubscriptionId,
                        principalSchema: "payment",
                        principalTable: "Subscriptions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "payment",
                table: "SubscriptionPrices",
                columns: new[] { "Id", "EpicInEc", "RareInEc", "Revision" },
                values: new object[] { new Guid("5b1c2a64-7d0e-4f3a-9c8e-1a2b3c4d5e6f"), 150, 50, 0L });

            migrationBuilder.CreateIndex(
                name: "IX_SubscriptionPeriods_SubscriptionId",
                schema: "payment",
                table: "SubscriptionPeriods",
                column: "SubscriptionId");

            migrationBuilder.CreateIndex(
                name: "IX_Subscriptions_BuyerId",
                schema: "payment",
                table: "Subscriptions",
                column: "BuyerId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SubscriptionPeriods",
                schema: "payment");

            migrationBuilder.DropTable(
                name: "SubscriptionPrices",
                schema: "payment");

            migrationBuilder.DropTable(
                name: "Subscriptions",
                schema: "payment");

            migrationBuilder.DropColumn(
                name: "SubscriptionDiscountInEc",
                schema: "payment",
                table: "WalletTransactions");

            migrationBuilder.DropColumn(
                name: "SubscriptionTier",
                schema: "payment",
                table: "WalletTransactions");
        }
    }
}

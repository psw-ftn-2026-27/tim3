using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Payment.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPartnerSales : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PartnerSaleId",
                schema: "payment",
                table: "WalletTransactions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PartnerReferral_CampaignId",
                schema: "payment",
                table: "OrderItems",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PartnerReferral_CollectionId",
                schema: "payment",
                table: "OrderItems",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PartnerReferral_PartnerId",
                schema: "payment",
                table: "OrderItems",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PartnerSales",
                schema: "payment",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PurchaseTokenId = table.Column<Guid>(type: "uuid", nullable: false),
                    BuyerId = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorId = table.Column<Guid>(type: "uuid", nullable: false),
                    PartnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    TourId = table.Column<Guid>(type: "uuid", nullable: false),
                    CollectionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CampaignId = table.Column<Guid>(type: "uuid", nullable: false),
                    PurchasedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FinalPriceInEc = table.Column<int>(type: "integer", nullable: false),
                    CommissionInEc = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PartnerSales", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PartnerSales_TourPurchaseTokens_PurchaseTokenId",
                        column: x => x.PurchaseTokenId,
                        principalSchema: "payment",
                        principalTable: "TourPurchaseTokens",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WalletTransactions_PartnerSaleId",
                schema: "payment",
                table: "WalletTransactions",
                column: "PartnerSaleId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PartnerSales_PurchaseTokenId",
                schema: "payment",
                table: "PartnerSales",
                column: "PurchaseTokenId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_WalletTransactions_PartnerSales_PartnerSaleId",
                schema: "payment",
                table: "WalletTransactions",
                column: "PartnerSaleId",
                principalSchema: "payment",
                principalTable: "PartnerSales",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_WalletTransactions_PartnerSales_PartnerSaleId",
                schema: "payment",
                table: "WalletTransactions");

            migrationBuilder.DropTable(
                name: "PartnerSales",
                schema: "payment");

            migrationBuilder.DropIndex(
                name: "IX_WalletTransactions_PartnerSaleId",
                schema: "payment",
                table: "WalletTransactions");

            migrationBuilder.DropColumn(
                name: "PartnerSaleId",
                schema: "payment",
                table: "WalletTransactions");

            migrationBuilder.DropColumn(
                name: "PartnerReferral_CampaignId",
                schema: "payment",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "PartnerReferral_CollectionId",
                schema: "payment",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "PartnerReferral_PartnerId",
                schema: "payment",
                table: "OrderItems");
        }
    }
}

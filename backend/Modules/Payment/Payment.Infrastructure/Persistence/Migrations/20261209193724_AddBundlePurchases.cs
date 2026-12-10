using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Payment.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBundlePurchases : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                LOCK TABLE payment."OrderItems", payment."Products" IN ACCESS EXCLUSIVE MODE;
                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1
                        FROM payment."OrderItems" item
                        LEFT JOIN payment."Products" product
                            ON product."Id" = item."ProductId"
                           AND product."TourId" = item."TourId"
                           AND product."BundleId" IS NULL
                        WHERE product."Id" IS NULL
                    ) THEN
                        RAISE EXCEPTION 'Cannot migrate Payment cart items: a legacy item does not reference its tour product.';
                    END IF;
                END $$;
                """);

            migrationBuilder.DropPrimaryKey(
                name: "PK_OrderItems",
                schema: "payment",
                table: "OrderItems");

            migrationBuilder.AddColumn<Guid>(
                name: "BundleId",
                schema: "payment",
                table: "WalletTransactions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "TourId",
                schema: "payment",
                table: "OrderItems",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "BundleId",
                schema: "payment",
                table: "OrderItems",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_OrderItems",
                schema: "payment",
                table: "OrderItems",
                columns: new[] { "ShoppingCartId", "ProductId" });

            migrationBuilder.CreateTable(
                name: "BundlePurchases",
                schema: "payment",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BuyerId = table.Column<Guid>(type: "uuid", nullable: false),
                    BundleId = table.Column<Guid>(type: "uuid", nullable: false),
                    PriceInEc = table.Column<int>(type: "integer", nullable: false),
                    PurchasedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CouponId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BundlePurchases", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BundlePurchases_BuyerId_BundleId",
                schema: "payment",
                table: "BundlePurchases",
                columns: new[] { "BuyerId", "BundleId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                LOCK TABLE payment."BundlePurchases", payment."OrderItems", payment."WalletTransactions" IN ACCESS EXCLUSIVE MODE;
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM payment."BundlePurchases")
                       OR EXISTS (SELECT 1 FROM payment."OrderItems" WHERE "BundleId" IS NOT NULL OR "TourId" IS NULL)
                       OR EXISTS (SELECT 1 FROM payment."WalletTransactions" WHERE "BundleId" IS NOT NULL) THEN
                        RAISE EXCEPTION 'Cannot roll back Payment bundle purchases while purchases, cart items or wallet history for bundles exist.';
                    END IF;
                    IF EXISTS (
                        SELECT 1 FROM payment."OrderItems"
                        GROUP BY "ShoppingCartId", "TourId" HAVING count(*) > 1
                    ) THEN
                        RAISE EXCEPTION 'Cannot restore the legacy Payment cart key: a cart contains duplicate tour IDs.';
                    END IF;
                END $$;
                """);

            migrationBuilder.DropTable(
                name: "BundlePurchases",
                schema: "payment");

            migrationBuilder.DropPrimaryKey(
                name: "PK_OrderItems",
                schema: "payment",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "BundleId",
                schema: "payment",
                table: "WalletTransactions");

            migrationBuilder.DropColumn(
                name: "BundleId",
                schema: "payment",
                table: "OrderItems");

            migrationBuilder.AlterColumn<Guid>(
                name: "TourId",
                schema: "payment",
                table: "OrderItems",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_OrderItems",
                schema: "payment",
                table: "OrderItems",
                columns: new[] { "ShoppingCartId", "TourId" });
        }
    }
}

using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Payment.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBundles : Migration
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
                        WHERE product."Id" IS NULL
                    ) THEN
                        RAISE EXCEPTION 'Cannot migrate Payment cart items: a legacy item does not reference its tour product.';
                    END IF;
                END $$;
                """);

            migrationBuilder.DropIndex(
                name: "IX_Products_TourId",
                schema: "payment",
                table: "Products");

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

            migrationBuilder.AddColumn<Guid>(
                name: "BundleId",
                schema: "payment",
                table: "Products",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsWithdrawn",
                schema: "payment",
                table: "Products",
                type: "boolean",
                nullable: false,
                defaultValue: false);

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

            migrationBuilder.CreateTable(
                name: "Bundles",
                schema: "payment",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    PriceInEc = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ProductIds = table.Column<List<Guid>>(type: "uuid[]", nullable: false, defaultValueSql: "'{}'::uuid[]"),
                    Revision = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bundles", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Products_TourId_BundleId",
                schema: "payment",
                table: "Products",
                columns: new[] { "TourId", "BundleId" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "IX_BundlePurchases_BuyerId_BundleId",
                schema: "payment",
                table: "BundlePurchases",
                columns: new[] { "BuyerId", "BundleId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Bundles_AuthorId",
                schema: "payment",
                table: "Bundles",
                column: "AuthorId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                LOCK TABLE payment."BundlePurchases", payment."Bundles", payment."OrderItems",
                    payment."Products", payment."WalletTransactions" IN ACCESS EXCLUSIVE MODE;
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM payment."BundlePurchases")
                       OR EXISTS (SELECT 1 FROM payment."OrderItems" WHERE "BundleId" IS NOT NULL OR "TourId" IS NULL)
                       OR EXISTS (SELECT 1 FROM payment."WalletTransactions" WHERE "BundleId" IS NOT NULL) THEN
                        RAISE EXCEPTION 'Cannot roll back Payment bundle purchases while purchases, cart items or wallet history for bundles exist.';
                    END IF;
                    IF EXISTS (SELECT 1 FROM payment."Bundles")
                       OR EXISTS (SELECT 1 FROM payment."Products" WHERE "BundleId" IS NOT NULL) THEN
                        RAISE EXCEPTION 'Cannot roll back AddBundles because Payment contains bundles or bundle products.';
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

            migrationBuilder.DropTable(
                name: "Bundles",
                schema: "payment");

            migrationBuilder.DropIndex(
                name: "IX_Products_TourId_BundleId",
                schema: "payment",
                table: "Products");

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
                table: "Products");

            migrationBuilder.DropColumn(
                name: "IsWithdrawn",
                schema: "payment",
                table: "Products");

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
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_OrderItems",
                schema: "payment",
                table: "OrderItems",
                columns: new[] { "ShoppingCartId", "TourId" });

            migrationBuilder.CreateIndex(
                name: "IX_Products_TourId",
                schema: "payment",
                table: "Products",
                column: "TourId",
                unique: true);
        }
    }
}

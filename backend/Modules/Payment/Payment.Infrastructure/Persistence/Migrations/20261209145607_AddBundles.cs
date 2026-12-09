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
            migrationBuilder.DropIndex(
                name: "IX_Products_TourId",
                schema: "payment",
                table: "Products");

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
                name: "IX_Bundles_AuthorId",
                schema: "payment",
                table: "Bundles",
                column: "AuthorId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $guard$
                BEGIN
                    LOCK TABLE payment."Bundles", payment."Products" IN ACCESS EXCLUSIVE MODE;

                    IF EXISTS (SELECT 1 FROM payment."Bundles")
                        OR EXISTS (SELECT 1 FROM payment."Products" WHERE "BundleId" IS NOT NULL)
                    THEN
                        RAISE EXCEPTION 'Cannot roll back AddBundles because Payment contains bundles or bundle products.';
                    END IF;
                END;
                $guard$;
                """);

            migrationBuilder.DropTable(
                name: "Bundles",
                schema: "payment");

            migrationBuilder.DropIndex(
                name: "IX_Products_TourId_BundleId",
                schema: "payment",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "BundleId",
                schema: "payment",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "IsWithdrawn",
                schema: "payment",
                table: "Products");

            migrationBuilder.CreateIndex(
                name: "IX_Products_TourId",
                schema: "payment",
                table: "Products",
                column: "TourId",
                unique: true);
        }
    }
}

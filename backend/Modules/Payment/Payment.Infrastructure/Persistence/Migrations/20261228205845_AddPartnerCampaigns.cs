using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Payment.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPartnerCampaigns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "PartnerCampaignRevision",
                schema: "payment",
                table: "Products",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.CreateTable(
                name: "PartnerCampaigns",
                schema: "payment",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Period_StartsOn = table.Column<DateOnly>(type: "date", nullable: false),
                    Period_EndsOn = table.Column<DateOnly>(type: "date", nullable: false),
                    CommissionRate_Percent = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ProductIds = table.Column<List<Guid>>(type: "uuid[]", nullable: false, defaultValueSql: "'{}'::uuid[]")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PartnerCampaigns", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PartnerCampaigns_AuthorId",
                schema: "payment",
                table: "PartnerCampaigns",
                column: "AuthorId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PartnerCampaigns",
                schema: "payment");

            migrationBuilder.DropColumn(
                name: "PartnerCampaignRevision",
                schema: "payment",
                table: "Products");
        }
    }
}

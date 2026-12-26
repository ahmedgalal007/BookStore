using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BookStore.Migrations.Postgres.Migrations;

/// <inheritdoc />
public partial class _20261226132808_AddInventory : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "LowStockLevel",
            table: "Books",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "PublisherStock",
            table: "Books",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "PublisherStockReportedAtUtc",
            table: "Books",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "StockMovements",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                BookId = table.Column<int>(type: "integer", nullable: false),
                Place = table.Column<int>(type: "integer", nullable: false),
                Reason = table.Column<int>(type: "integer", nullable: false),
                Change = table.Column<int>(type: "integer", nullable: false),
                Balance = table.Column<int>(type: "integer", nullable: false),
                OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                OrderId = table.Column<int>(type: "integer", nullable: true),
                Note = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StockMovements", x => x.Id);
                table.ForeignKey(
                    name: "FK_StockMovements_Books_BookId",
                    column: x => x.BookId,
                    principalTable: "Books",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_StockMovements_Orders_OrderId",
                    column: x => x.OrderId,
                    principalTable: "Orders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_StockMovements_BookId",
            table: "StockMovements",
            column: "BookId");

        migrationBuilder.CreateIndex(
            name: "IX_StockMovements_OrderId",
            table: "StockMovements",
            column: "OrderId");

        // The history of the books that are already there starts with what they have now.
        migrationBuilder.Sql("""
            INSERT INTO "StockMovements" ("BookId", "Place", "Reason", "Change", "Balance", "OccurredAtUtc")
            SELECT "Id", 1, 1, "StockQuantity", "StockQuantity", now()
            FROM "Books"
            WHERE "StockQuantity" > 0
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "StockMovements");

        migrationBuilder.DropColumn(
            name: "LowStockLevel",
            table: "Books");

        migrationBuilder.DropColumn(
            name: "PublisherStock",
            table: "Books");

        migrationBuilder.DropColumn(
            name: "PublisherStockReportedAtUtc",
            table: "Books");
    }
}

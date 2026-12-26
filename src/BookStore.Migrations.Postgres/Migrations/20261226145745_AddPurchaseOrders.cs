using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BookStore.Migrations.Postgres.Migrations;

/// <inheritdoc />
public partial class _20261226145745_AddPurchaseOrders : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "PurchaseOrderId",
            table: "StockMovements",
            type: "integer",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "PurchaseOrders",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                PublisherId = table.Column<int>(type: "integer", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                SentAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                ExpectedOn = table.Column<DateOnly>(type: "date", nullable: true),
                Version = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PurchaseOrders", x => x.Id);
                table.ForeignKey(
                    name: "FK_PurchaseOrders_Publishers_PublisherId",
                    column: x => x.PublisherId,
                    principalTable: "Publishers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "PurchaseOrderLines",
            columns: table => new
            {
                BookId = table.Column<int>(type: "integer", nullable: false),
                PurchaseOrderId = table.Column<int>(type: "integer", nullable: false),
                Quantity = table.Column<int>(type: "integer", nullable: false),
                ReceivedQuantity = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PurchaseOrderLines", x => new { x.PurchaseOrderId, x.BookId });
                table.ForeignKey(
                    name: "FK_PurchaseOrderLines_Books_BookId",
                    column: x => x.BookId,
                    principalTable: "Books",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_PurchaseOrderLines_PurchaseOrders_PurchaseOrderId",
                    column: x => x.PurchaseOrderId,
                    principalTable: "PurchaseOrders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_StockMovements_PurchaseOrderId",
            table: "StockMovements",
            column: "PurchaseOrderId");

        migrationBuilder.CreateIndex(
            name: "IX_PurchaseOrderLines_BookId",
            table: "PurchaseOrderLines",
            column: "BookId");

        migrationBuilder.CreateIndex(
            name: "IX_PurchaseOrders_PublisherId",
            table: "PurchaseOrders",
            column: "PublisherId");

        migrationBuilder.CreateIndex(
            name: "IX_PurchaseOrders_Status",
            table: "PurchaseOrders",
            column: "Status");

        migrationBuilder.AddForeignKey(
            name: "FK_StockMovements_PurchaseOrders_PurchaseOrderId",
            table: "StockMovements",
            column: "PurchaseOrderId",
            principalTable: "PurchaseOrders",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_StockMovements_PurchaseOrders_PurchaseOrderId",
            table: "StockMovements");

        migrationBuilder.DropTable(
            name: "PurchaseOrderLines");

        migrationBuilder.DropTable(
            name: "PurchaseOrders");

        migrationBuilder.DropIndex(
            name: "IX_StockMovements_PurchaseOrderId",
            table: "StockMovements");

        migrationBuilder.DropColumn(
            name: "PurchaseOrderId",
            table: "StockMovements");
    }
}

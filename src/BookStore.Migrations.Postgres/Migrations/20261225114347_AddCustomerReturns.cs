using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BookStore.Migrations.Postgres.Migrations;

/// <inheritdoc />
public partial class _20261225114347_AddCustomerReturns : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "QuantityInReturns",
            table: "OrderLines",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<decimal>(
            name: "CreditedAmount",
            table: "Invoices",
            type: "numeric(18,3)",
            precision: 18,
            scale: 3,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<int>(
            name: "CreditedQuantity",
            table: "InvoiceLines",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.CreateTable(
            name: "CustomerReturns",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                OrderId = table.Column<int>(type: "integer", nullable: false),
                InvoiceId = table.Column<int>(type: "integer", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                Reason = table.Column<int>(type: "integer", nullable: false),
                Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                ReceivedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CustomerReturns", x => x.Id);
                table.ForeignKey(
                    name: "FK_CustomerReturns_Invoices_InvoiceId",
                    column: x => x.InvoiceId,
                    principalTable: "Invoices",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_CustomerReturns_Orders_OrderId",
                    column: x => x.OrderId,
                    principalTable: "Orders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "CustomerReturnLines",
            columns: table => new
            {
                BookId = table.Column<int>(type: "integer", nullable: false),
                CustomerReturnId = table.Column<int>(type: "integer", nullable: false),
                Quantity = table.Column<int>(type: "integer", nullable: false),
                RestockedQuantity = table.Column<int>(type: "integer", nullable: false),
                DamagedQuantity = table.Column<int>(type: "integer", nullable: false),
                Credit = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CustomerReturnLines", x => new { x.CustomerReturnId, x.BookId });
                table.ForeignKey(
                    name: "FK_CustomerReturnLines_Books_BookId",
                    column: x => x.BookId,
                    principalTable: "Books",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_CustomerReturnLines_CustomerReturns_CustomerReturnId",
                    column: x => x.CustomerReturnId,
                    principalTable: "CustomerReturns",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_CustomerReturnLines_BookId",
            table: "CustomerReturnLines",
            column: "BookId");

        migrationBuilder.CreateIndex(
            name: "IX_CustomerReturns_InvoiceId",
            table: "CustomerReturns",
            column: "InvoiceId");

        migrationBuilder.CreateIndex(
            name: "IX_CustomerReturns_OrderId",
            table: "CustomerReturns",
            column: "OrderId");

        migrationBuilder.CreateIndex(
            name: "IX_CustomerReturns_ReceivedAtUtc",
            table: "CustomerReturns",
            column: "ReceivedAtUtc");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "CustomerReturnLines");

        migrationBuilder.DropTable(
            name: "CustomerReturns");

        migrationBuilder.DropColumn(
            name: "QuantityInReturns",
            table: "OrderLines");

        migrationBuilder.DropColumn(
            name: "CreditedAmount",
            table: "Invoices");

        migrationBuilder.DropColumn(
            name: "CreditedQuantity",
            table: "InvoiceLines");
    }
}

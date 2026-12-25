using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BookStore.Migrations.SqlServer.Migrations;

/// <inheritdoc />
public partial class _20261225131205_AddElectronicCreditNotes : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ElectronicCreditNotes",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ReturnId = table.Column<int>(type: "int", nullable: false),
                InvoiceId = table.Column<int>(type: "int", nullable: false),
                IsProduction = table.Column<bool>(type: "bit", nullable: false),
                Status = table.Column<int>(type: "int", nullable: false),
                Content = table.Column<string>(type: "nvarchar(max)", nullable: false),
                SentAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                CheckedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                Uuid = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                LongId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                Error = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                CancelReason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                Version = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ElectronicCreditNotes", x => x.Id);
                table.ForeignKey(
                    name: "FK_ElectronicCreditNotes_CustomerReturns_ReturnId",
                    column: x => x.ReturnId,
                    principalTable: "CustomerReturns",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ElectronicCreditNotes_Invoices_InvoiceId",
                    column: x => x.InvoiceId,
                    principalTable: "Invoices",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ElectronicCreditNotes_InvoiceId",
            table: "ElectronicCreditNotes",
            column: "InvoiceId");

        migrationBuilder.CreateIndex(
            name: "IX_ElectronicCreditNotes_ReturnId_IsProduction",
            table: "ElectronicCreditNotes",
            columns: new[] { "ReturnId", "IsProduction" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ElectronicCreditNotes_Status",
            table: "ElectronicCreditNotes",
            column: "Status");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ElectronicCreditNotes");
    }
}

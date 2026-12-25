using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BookStore.Migrations.SqlServer.Migrations;

/// <inheritdoc />
public partial class _20261225133812_ElectronicReceipts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "ReceiptsSinceUtc",
            table: "TaxProfiles",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "SubmissionId",
            table: "ElectronicInvoices",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "SubmissionId",
            table: "ElectronicCreditNotes",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "ElectronicReceipts",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Number = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                InvoiceId = table.Column<int>(type: "int", nullable: false),
                ReturnId = table.Column<int>(type: "int", nullable: true),
                DeviceSerialNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Sequence = table.Column<int>(type: "int", nullable: false),
                PreviousReceiptUuid = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                ReceiptUuid = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                PublicUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                IsProduction = table.Column<bool>(type: "bit", nullable: false),
                Status = table.Column<int>(type: "int", nullable: false),
                Content = table.Column<string>(type: "nvarchar(max)", nullable: false),
                SentAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                CheckedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                Uuid = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                LongId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                SubmissionId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                Error = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                CancelReason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                Version = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ElectronicReceipts", x => x.Id);
                table.ForeignKey(
                    name: "FK_ElectronicReceipts_CustomerReturns_ReturnId",
                    column: x => x.ReturnId,
                    principalTable: "CustomerReturns",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ElectronicReceipts_Invoices_InvoiceId",
                    column: x => x.InvoiceId,
                    principalTable: "Invoices",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ElectronicReceipts_DeviceSerialNumber_IsProduction_Sequence",
            table: "ElectronicReceipts",
            columns: new[] { "DeviceSerialNumber", "IsProduction", "Sequence" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ElectronicReceipts_InvoiceId",
            table: "ElectronicReceipts",
            column: "InvoiceId");

        migrationBuilder.CreateIndex(
            name: "IX_ElectronicReceipts_Number_IsProduction",
            table: "ElectronicReceipts",
            columns: new[] { "Number", "IsProduction" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ElectronicReceipts_ReturnId",
            table: "ElectronicReceipts",
            column: "ReturnId");

        migrationBuilder.CreateIndex(
            name: "IX_ElectronicReceipts_Status",
            table: "ElectronicReceipts",
            column: "Status");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ElectronicReceipts");

        migrationBuilder.DropColumn(
            name: "ReceiptsSinceUtc",
            table: "TaxProfiles");

        migrationBuilder.DropColumn(
            name: "SubmissionId",
            table: "ElectronicInvoices");

        migrationBuilder.DropColumn(
            name: "SubmissionId",
            table: "ElectronicCreditNotes");
    }
}

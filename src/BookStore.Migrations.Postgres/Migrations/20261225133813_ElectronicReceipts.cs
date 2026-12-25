using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BookStore.Migrations.Postgres.Migrations;

/// <inheritdoc />
public partial class _20261225133813_ElectronicReceipts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "ReceiptsSinceUtc",
            table: "TaxProfiles",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "SubmissionId",
            table: "ElectronicInvoices",
            type: "character varying(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "SubmissionId",
            table: "ElectronicCreditNotes",
            type: "character varying(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "ElectronicReceipts",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                InvoiceId = table.Column<int>(type: "integer", nullable: false),
                ReturnId = table.Column<int>(type: "integer", nullable: true),
                DeviceSerialNumber = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Sequence = table.Column<int>(type: "integer", nullable: false),
                PreviousReceiptUuid = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                ReceiptUuid = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                PublicUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                IsProduction = table.Column<bool>(type: "boolean", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                Content = table.Column<string>(type: "text", nullable: false),
                SentAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                CheckedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                Uuid = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                LongId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                SubmissionId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                Error = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                CancelReason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Version = table.Column<int>(type: "integer", nullable: false)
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

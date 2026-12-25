using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BookStore.Migrations.SqlServer.Migrations;

/// <inheritdoc />
public partial class _20261225121733_AddTaxAndElectronicInvoices : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<decimal>(
            name: "ShippingVat",
            table: "Orders",
            type: "decimal(18,3)",
            precision: 18,
            scale: 3,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<decimal>(
            name: "ShippingVatRate",
            table: "Orders",
            type: "decimal(5,2)",
            precision: 5,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<int>(
            name: "ShippingVatTreatment",
            table: "Orders",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<decimal>(
            name: "Vat",
            table: "OrderLines",
            type: "decimal(18,3)",
            precision: 18,
            scale: 3,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<decimal>(
            name: "VatRate",
            table: "OrderLines",
            type: "decimal(5,2)",
            precision: 5,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<int>(
            name: "VatTreatment",
            table: "OrderLines",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<decimal>(
            name: "ShippingVat",
            table: "Invoices",
            type: "decimal(18,3)",
            precision: 18,
            scale: 3,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<decimal>(
            name: "ShippingVatRate",
            table: "Invoices",
            type: "decimal(5,2)",
            precision: 5,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<int>(
            name: "ShippingVatTreatment",
            table: "Invoices",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<decimal>(
            name: "Vat",
            table: "Invoices",
            type: "decimal(18,3)",
            precision: 18,
            scale: 3,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<decimal>(
            name: "Vat",
            table: "InvoiceLines",
            type: "decimal(18,3)",
            precision: 18,
            scale: 3,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<decimal>(
            name: "VatRate",
            table: "InvoiceLines",
            type: "decimal(5,2)",
            precision: 5,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<int>(
            name: "VatTreatment",
            table: "InvoiceLines",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<string>(
            name: "TaxDetails_Address_BuildingNumber",
            table: "Customers",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "TaxDetails_Address_City",
            table: "Customers",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "TaxDetails_Address_Governorate",
            table: "Customers",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "TaxDetails_Address_Street",
            table: "Customers",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "TaxDetails_Country",
            table: "Customers",
            type: "nvarchar(2)",
            maxLength: 2,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "TaxDetails_TaxId",
            table: "Customers",
            type: "nvarchar(30)",
            maxLength: 30,
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "TaxDetails_Type",
            table: "Customers",
            type: "int",
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "CreditVat",
            table: "CustomerReturnLines",
            type: "decimal(18,3)",
            precision: 18,
            scale: 3,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<bool>(
            name: "IsVatable",
            table: "Books",
            type: "bit",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<string>(
            name: "ItemCode",
            table: "Books",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "ElectronicInvoices",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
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
                table.PrimaryKey("PK_ElectronicInvoices", x => x.Id);
                table.ForeignKey(
                    name: "FK_ElectronicInvoices_Invoices_InvoiceId",
                    column: x => x.InvoiceId,
                    principalTable: "Invoices",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "TaxProfiles",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false),
                ChargesVat = table.Column<bool>(type: "bit", nullable: false),
                StandardRate = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                IsShippingVatable = table.Column<bool>(type: "bit", nullable: false),
                CompanyName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                RegistrationNumber = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                BranchId = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                ActivityCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                Address_Governorate = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Address_City = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Address_Street = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Address_BuildingNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                BookItemCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                ShippingItemCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                NationalIdThreshold = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TaxProfiles", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ElectronicInvoices_InvoiceId_IsProduction",
            table: "ElectronicInvoices",
            columns: new[] { "InvoiceId", "IsProduction" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ElectronicInvoices_Status",
            table: "ElectronicInvoices",
            column: "Status");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ElectronicInvoices");

        migrationBuilder.DropTable(
            name: "TaxProfiles");

        migrationBuilder.DropColumn(
            name: "ShippingVat",
            table: "Orders");

        migrationBuilder.DropColumn(
            name: "ShippingVatRate",
            table: "Orders");

        migrationBuilder.DropColumn(
            name: "ShippingVatTreatment",
            table: "Orders");

        migrationBuilder.DropColumn(
            name: "Vat",
            table: "OrderLines");

        migrationBuilder.DropColumn(
            name: "VatRate",
            table: "OrderLines");

        migrationBuilder.DropColumn(
            name: "VatTreatment",
            table: "OrderLines");

        migrationBuilder.DropColumn(
            name: "ShippingVat",
            table: "Invoices");

        migrationBuilder.DropColumn(
            name: "ShippingVatRate",
            table: "Invoices");

        migrationBuilder.DropColumn(
            name: "ShippingVatTreatment",
            table: "Invoices");

        migrationBuilder.DropColumn(
            name: "Vat",
            table: "Invoices");

        migrationBuilder.DropColumn(
            name: "Vat",
            table: "InvoiceLines");

        migrationBuilder.DropColumn(
            name: "VatRate",
            table: "InvoiceLines");

        migrationBuilder.DropColumn(
            name: "VatTreatment",
            table: "InvoiceLines");

        migrationBuilder.DropColumn(
            name: "TaxDetails_Address_BuildingNumber",
            table: "Customers");

        migrationBuilder.DropColumn(
            name: "TaxDetails_Address_City",
            table: "Customers");

        migrationBuilder.DropColumn(
            name: "TaxDetails_Address_Governorate",
            table: "Customers");

        migrationBuilder.DropColumn(
            name: "TaxDetails_Address_Street",
            table: "Customers");

        migrationBuilder.DropColumn(
            name: "TaxDetails_Country",
            table: "Customers");

        migrationBuilder.DropColumn(
            name: "TaxDetails_TaxId",
            table: "Customers");

        migrationBuilder.DropColumn(
            name: "TaxDetails_Type",
            table: "Customers");

        migrationBuilder.DropColumn(
            name: "CreditVat",
            table: "CustomerReturnLines");

        migrationBuilder.DropColumn(
            name: "IsVatable",
            table: "Books");

        migrationBuilder.DropColumn(
            name: "ItemCode",
            table: "Books");
    }
}

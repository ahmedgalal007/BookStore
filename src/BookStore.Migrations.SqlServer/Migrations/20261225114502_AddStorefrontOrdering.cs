using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BookStore.Migrations.SqlServer.Migrations;

/// <inheritdoc />
public partial class _20261225114502_AddStorefrontOrdering : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "CheckoutId",
            table: "Orders",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "CustomerAccounts",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                CustomerId = table.Column<int>(type: "int", nullable: false),
                NormalizedEmail = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                Email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                PasswordHash = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                FailedSignIns = table.Column<int>(type: "int", nullable: false),
                LockedUntilUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                ResetTokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                ResetTokenCreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CustomerAccounts", x => x.Id);
                table.ForeignKey(
                    name: "FK_CustomerAccounts_Customers_CustomerId",
                    column: x => x.CustomerId,
                    principalTable: "Customers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "CustomerSessions",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                TokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                AccountId = table.Column<int>(type: "int", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                ExpiresAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CustomerSessions", x => x.Id);
                table.ForeignKey(
                    name: "FK_CustomerSessions_CustomerAccounts_AccountId",
                    column: x => x.AccountId,
                    principalTable: "CustomerAccounts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Orders_CustomerId_CheckoutId",
            table: "Orders",
            columns: new[] { "CustomerId", "CheckoutId" },
            unique: true,
            filter: "[CheckoutId] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_CustomerAccounts_CustomerId",
            table: "CustomerAccounts",
            column: "CustomerId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_CustomerAccounts_NormalizedEmail",
            table: "CustomerAccounts",
            column: "NormalizedEmail",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_CustomerAccounts_ResetTokenHash",
            table: "CustomerAccounts",
            column: "ResetTokenHash",
            unique: true,
            filter: "[ResetTokenHash] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_CustomerSessions_AccountId",
            table: "CustomerSessions",
            column: "AccountId");

        migrationBuilder.CreateIndex(
            name: "IX_CustomerSessions_TokenHash",
            table: "CustomerSessions",
            column: "TokenHash",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "CustomerSessions");

        migrationBuilder.DropTable(
            name: "CustomerAccounts");

        migrationBuilder.DropIndex(
            name: "IX_Orders_CustomerId_CheckoutId",
            table: "Orders");

        migrationBuilder.DropColumn(
            name: "CheckoutId",
            table: "Orders");
    }
}

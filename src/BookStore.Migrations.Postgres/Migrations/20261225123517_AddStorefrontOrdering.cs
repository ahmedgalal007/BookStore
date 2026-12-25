using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BookStore.Migrations.Postgres.Migrations;

/// <inheritdoc />
public partial class _20261225123517_AddStorefrontOrdering : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "CheckoutId",
            table: "Orders",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "CustomerAccounts",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                CustomerId = table.Column<int>(type: "integer", nullable: false),
                NormalizedEmail = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                Email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                PasswordHash = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                FailedSignIns = table.Column<int>(type: "integer", nullable: false),
                LockedUntilUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                ResetTokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                ResetTokenCreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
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
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                AccountId = table.Column<int>(type: "integer", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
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
            unique: true);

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
            unique: true);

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

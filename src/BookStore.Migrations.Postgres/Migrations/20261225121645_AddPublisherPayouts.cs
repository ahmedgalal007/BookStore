using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BookStore.Migrations.Postgres.Migrations;

/// <inheritdoc />
public partial class _20261225121645_AddPublisherPayouts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "PaymentDays",
            table: "Publishers",
            type: "integer",
            nullable: false,
            defaultValue: 30);

        migrationBuilder.AddColumn<int>(
            name: "PayoutVersion",
            table: "Publishers",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<int>(
            name: "ShareBasis",
            table: "Publishers",
            type: "integer",
            nullable: false,
            defaultValue: 1);

        migrationBuilder.AddColumn<decimal>(
            name: "SharePercent",
            table: "Publishers",
            type: "numeric(5,2)",
            precision: 5,
            scale: 2,
            nullable: false,
            defaultValue: 60m);

        migrationBuilder.CreateTable(
            name: "Payouts",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                PublisherId = table.Column<int>(type: "integer", nullable: false),
                Amount = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                Method = table.Column<int>(type: "integer", nullable: false),
                Reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                PaidOn = table.Column<DateOnly>(type: "date", nullable: false),
                RecordedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                CancelledAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Payouts", x => x.Id);
                table.ForeignKey(
                    name: "FK_Payouts_Publishers_PublisherId",
                    column: x => x.PublisherId,
                    principalTable: "Publishers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "PublisherEarnings",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                PublisherId = table.Column<int>(type: "integer", nullable: false),
                InvoiceId = table.Column<int>(type: "integer", nullable: false),
                BookId = table.Column<int>(type: "integer", nullable: false),
                Copies = table.Column<int>(type: "integer", nullable: false),
                Amount = table.Column<decimal>(type: "numeric(18,3)", precision: 18, scale: 3, nullable: false),
                EarnedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                DueOn = table.Column<DateOnly>(type: "date", nullable: false),
                ReturnedCopies = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PublisherEarnings", x => x.Id);
                table.ForeignKey(
                    name: "FK_PublisherEarnings_Books_BookId",
                    column: x => x.BookId,
                    principalTable: "Books",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_PublisherEarnings_Invoices_InvoiceId",
                    column: x => x.InvoiceId,
                    principalTable: "Invoices",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_PublisherEarnings_Publishers_PublisherId",
                    column: x => x.PublisherId,
                    principalTable: "Publishers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Payouts_PublisherId",
            table: "Payouts",
            column: "PublisherId");

        migrationBuilder.CreateIndex(
            name: "IX_PublisherEarnings_BookId",
            table: "PublisherEarnings",
            column: "BookId");

        migrationBuilder.CreateIndex(
            name: "IX_PublisherEarnings_InvoiceId",
            table: "PublisherEarnings",
            column: "InvoiceId");

        migrationBuilder.CreateIndex(
            name: "IX_PublisherEarnings_PublisherId",
            table: "PublisherEarnings",
            column: "PublisherId");

        // Sales made before this migration get the terms that every publisher starts with.
        migrationBuilder.Sql("""
            INSERT INTO "PublisherEarnings"
              ("PublisherId", "InvoiceId", "BookId", "Copies", "Amount", "EarnedAtUtc", "DueOn", "ReturnedCopies")
            SELECT b."PublisherId", i."Id", l."BookId", l."Quantity", ROUND(l."Total" * i."ExchangeRate" * 0.60, 2),
              i."IssuedAtUtc", CAST(i."IssuedAtUtc" AT TIME ZONE 'Africa/Cairo' AS date) + 30,
              l."CreditedQuantity"
            FROM "InvoiceLines" l
            JOIN "Invoices" i ON i."Id" = l."InvoiceId"
            JOIN "Books" b ON b."Id" = l."BookId"
            """);

        // Their returns so far, as one earning per book on the day of its last return.
        migrationBuilder.Sql("""
            INSERT INTO "PublisherEarnings"
              ("PublisherId", "InvoiceId", "BookId", "Copies", "Amount", "EarnedAtUtc", "DueOn", "ReturnedCopies")
            SELECT e."PublisherId", e."InvoiceId", e."BookId", -e."ReturnedCopies",
              -ROUND(e."Amount" * e."ReturnedCopies" / e."Copies", 2), MAX(r."ReceivedAtUtc"), e."DueOn", 0
            FROM "PublisherEarnings" e
            JOIN "CustomerReturns" r ON r."InvoiceId" = e."InvoiceId" AND r."Status" = 2
            JOIN "CustomerReturnLines" l ON l."CustomerReturnId" = r."Id" AND l."BookId" = e."BookId"
              AND l."RestockedQuantity" + l."DamagedQuantity" > 0
            WHERE e."ReturnedCopies" > 0
            GROUP BY e."Id", e."PublisherId", e."InvoiceId", e."BookId", e."Copies", e."Amount", e."DueOn", e."ReturnedCopies"
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Payouts");

        migrationBuilder.DropTable(
            name: "PublisherEarnings");

        migrationBuilder.DropColumn(
            name: "PaymentDays",
            table: "Publishers");

        migrationBuilder.DropColumn(
            name: "PayoutVersion",
            table: "Publishers");

        migrationBuilder.DropColumn(
            name: "ShareBasis",
            table: "Publishers");

        migrationBuilder.DropColumn(
            name: "SharePercent",
            table: "Publishers");
    }
}

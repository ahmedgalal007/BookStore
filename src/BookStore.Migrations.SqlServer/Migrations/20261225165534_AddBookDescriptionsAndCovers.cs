using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BookStore.Migrations.SqlServer.Migrations;

/// <inheritdoc />
public partial class _20261225165534_AddBookDescriptionsAndCovers : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "CoverId",
            table: "Books",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Description",
            table: "Books",
            type: "nvarchar(max)",
            maxLength: 20000,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "BookCovers",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Large = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                Small = table.Column<byte[]>(type: "varbinary(max)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BookCovers", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Books_CoverId",
            table: "Books",
            column: "CoverId",
            unique: true,
            filter: "[CoverId] IS NOT NULL");

        migrationBuilder.AddForeignKey(
            name: "FK_Books_BookCovers_CoverId",
            table: "Books",
            column: "CoverId",
            principalTable: "BookCovers",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Books_BookCovers_CoverId",
            table: "Books");

        migrationBuilder.DropTable(
            name: "BookCovers");

        migrationBuilder.DropIndex(
            name: "IX_Books_CoverId",
            table: "Books");

        migrationBuilder.DropColumn(
            name: "CoverId",
            table: "Books");

        migrationBuilder.DropColumn(
            name: "Description",
            table: "Books");
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BookStore.Migrations.Postgres.Migrations;

/// <inheritdoc />
public partial class _20261225145936_AddStaffActivity : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ActivityEntries",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                StaffUserId = table.Column<int>(type: "integer", nullable: false),
                StaffName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Action = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                Subject = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                SubjectId = table.Column<int>(type: "integer", nullable: true),
                SubjectText = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                Details = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ActivityEntries", x => x.Id);
                table.ForeignKey(
                    name: "FK_ActivityEntries_StaffUsers_StaffUserId",
                    column: x => x.StaffUserId,
                    principalTable: "StaffUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ActivityEntries_OccurredAtUtc",
            table: "ActivityEntries",
            column: "OccurredAtUtc");

        migrationBuilder.CreateIndex(
            name: "IX_ActivityEntries_StaffUserId",
            table: "ActivityEntries",
            column: "StaffUserId");

        migrationBuilder.CreateIndex(
            name: "IX_ActivityEntries_Subject_SubjectId",
            table: "ActivityEntries",
            columns: new[] { "Subject", "SubjectId" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ActivityEntries");
    }
}

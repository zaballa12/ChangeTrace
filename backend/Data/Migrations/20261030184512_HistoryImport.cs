using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChangeTrace.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class HistoryImport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "history_import_months",
                table: "repositories",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "history_imported_at",
                table: "repositories",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "history_imported_commits",
                table: "repositories",
                type: "integer",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "push_event_id",
                table: "commits",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.UpdateData(
                table: "repositories",
                keyColumn: "id",
                keyValue: 1,
                columns: new[] { "history_import_months", "history_imported_at", "history_imported_commits" },
                values: new object[] { null, null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "history_import_months",
                table: "repositories");

            migrationBuilder.DropColumn(
                name: "history_imported_at",
                table: "repositories");

            migrationBuilder.DropColumn(
                name: "history_imported_commits",
                table: "repositories");

            migrationBuilder.AlterColumn<int>(
                name: "push_event_id",
                table: "commits",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);
        }
    }
}

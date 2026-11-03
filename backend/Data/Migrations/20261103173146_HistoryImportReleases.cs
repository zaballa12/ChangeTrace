using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChangeTrace.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class HistoryImportReleases : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "history_import_releases",
                table: "repositories",
                type: "integer",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "repositories",
                keyColumn: "id",
                keyValue: 1,
                column: "history_import_releases",
                value: null);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "history_import_releases",
                table: "repositories");
        }
    }
}

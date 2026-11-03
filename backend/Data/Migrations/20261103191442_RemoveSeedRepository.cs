using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChangeTrace.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemoveSeedRepository : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "repository_settings",
                keyColumn: "id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "repositories",
                keyColumn: "id",
                keyValue: 1);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "repositories",
                columns: new[] { "id", "created_at", "full_name", "github_repository_id", "history_import_months", "history_import_releases", "history_imported_at", "history_imported_commits", "icon_content", "icon_content_type", "icon_updated_at", "name", "owner" },
                values: new object[] { 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "zaballa12/FileOrganizer", 1054569213L, null, null, null, null, null, null, null, "FileOrganizer", "zaballa12" });

            migrationBuilder.InsertData(
                table: "repository_settings",
                columns: new[] { "id", "ai_model", "ai_provider", "branch", "github_token", "github_webhook_secret", "is_active", "repository_id", "updated_at" },
                values: new object[] { 1, null, 0, "main", null, null, true, 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) });
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgenteDocumentacao.Data.Migrations
{
    /// <inheritdoc />
    public partial class CredenciaisPorRepositorio : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "GitHubToken",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "GitHubWebhookSecret",
                table: "Settings");

            migrationBuilder.AddColumn<string>(
                name: "GitHubToken",
                table: "RepositorySettings",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GitHubWebhookSecret",
                table: "RepositorySettings",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "RepositorySettings",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "GitHubToken", "GitHubWebhookSecret" },
                values: new object[] { null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "GitHubToken",
                table: "RepositorySettings");

            migrationBuilder.DropColumn(
                name: "GitHubWebhookSecret",
                table: "RepositorySettings");

            migrationBuilder.AddColumn<string>(
                name: "GitHubToken",
                table: "Settings",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GitHubWebhookSecret",
                table: "Settings",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Settings",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "GitHubToken", "GitHubWebhookSecret" },
                values: new object[] { null, null });
        }
    }
}

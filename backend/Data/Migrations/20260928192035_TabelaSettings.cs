using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AgenteDocumentacao.Data.Migrations
{
    /// <inheritdoc />
    public partial class TabelaSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Settings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    GitHubOwner = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    GitHubRepo = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    GitHubBranch = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    GitHubToken = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    GitHubWebhookSecret = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    AnalysisProvider = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AnalysisModel = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    QueuePollingSeconds = table.Column<int>(type: "integer", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Settings", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "Settings",
                columns: new[] { "Id", "AnalysisModel", "AnalysisProvider", "GitHubBranch", "GitHubOwner", "GitHubRepo", "GitHubToken", "GitHubWebhookSecret", "QueuePollingSeconds", "UpdatedAt" },
                values: new object[] { 1, null, null, "main", "zaballa12", "FileOrganizer", null, null, 10, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Settings");
        }
    }
}

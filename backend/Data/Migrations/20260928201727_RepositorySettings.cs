using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AgenteDocumentacao.Data.Migrations
{
    /// <inheritdoc />
    public partial class RepositorySettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Branch",
                table: "Repositories");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Repositories");

            migrationBuilder.CreateTable(
                name: "RepositorySettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RepositoryId = table.Column<int>(type: "integer", nullable: false),
                    Branch = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    AnalysisProvider = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AnalysisModel = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RepositorySettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RepositorySettings_Repositories_RepositoryId",
                        column: x => x.RepositoryId,
                        principalTable: "Repositories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "RepositorySettings",
                columns: new[] { "Id", "AnalysisModel", "AnalysisProvider", "Branch", "IsActive", "RepositoryId", "UpdatedAt" },
                values: new object[] { 1, null, null, "main", true, 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) });

            migrationBuilder.CreateIndex(
                name: "IX_RepositorySettings_RepositoryId",
                table: "RepositorySettings",
                column: "RepositoryId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RepositorySettings");

            migrationBuilder.AddColumn<string>(
                name: "Branch",
                table: "Repositories",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Repositories",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.UpdateData(
                table: "Repositories",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Branch", "IsActive" },
                values: new object[] { "main", true });
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgenteDocumentacao.Data.Migrations
{
    /// <inheritdoc />
    public partial class RenomearAiProvider : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "AnalysisProvider",
                table: "RepositorySettings",
                newName: "AiProvider");

            migrationBuilder.RenameColumn(
                name: "AnalysisModel",
                table: "RepositorySettings",
                newName: "AiModel");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "AiProvider",
                table: "RepositorySettings",
                newName: "AnalysisProvider");

            migrationBuilder.RenameColumn(
                name: "AiModel",
                table: "RepositorySettings",
                newName: "AnalysisModel");
        }
    }
}

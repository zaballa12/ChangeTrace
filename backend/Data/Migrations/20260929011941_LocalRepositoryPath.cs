using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgenteDocumentacao.Data.Migrations
{
    /// <inheritdoc />
    public partial class LocalRepositoryPath : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LocalRepositoryPath",
                table: "RepositorySettings",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "RepositorySettings",
                keyColumn: "Id",
                keyValue: 1,
                column: "LocalRepositoryPath",
                value: null);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LocalRepositoryPath",
                table: "RepositorySettings");
        }
    }
}

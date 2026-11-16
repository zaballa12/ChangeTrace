using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChangeTrace.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class CommitAnalysisLocation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "location",
                table: "commit_analyses",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "location",
                table: "commit_analyses");
        }
    }
}

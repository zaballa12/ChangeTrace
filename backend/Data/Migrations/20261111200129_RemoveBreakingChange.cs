using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChangeTrace.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemoveBreakingChange : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_commit_analyses_is_breaking_change",
                table: "commit_analyses");

            migrationBuilder.DropColumn(
                name: "is_breaking_change",
                table: "commit_analyses");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "is_breaking_change",
                table: "commit_analyses",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "ix_commit_analyses_is_breaking_change",
                table: "commit_analyses",
                column: "is_breaking_change");
        }
    }
}

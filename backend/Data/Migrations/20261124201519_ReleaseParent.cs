using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChangeTrace.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseParent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "parent_release_id",
                table: "releases",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_releases_parent_release_id",
                table: "releases",
                column: "parent_release_id");

            migrationBuilder.AddForeignKey(
                name: "fk_releases_releases_parent_release_id",
                table: "releases",
                column: "parent_release_id",
                principalTable: "releases",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_releases_releases_parent_release_id",
                table: "releases");

            migrationBuilder.DropIndex(
                name: "ix_releases_parent_release_id",
                table: "releases");

            migrationBuilder.DropColumn(
                name: "parent_release_id",
                table: "releases");
        }
    }
}

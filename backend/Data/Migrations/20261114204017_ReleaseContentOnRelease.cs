using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ChangeTrace.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseContentOnRelease : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // os itens apontavam pro id de release_contents; esse id nao vale como id de release
            migrationBuilder.Sql("DELETE FROM release_content_items;");

            migrationBuilder.DropForeignKey(
                name: "fk_release_content_items_release_contents_release_content_id",
                table: "release_content_items");

            migrationBuilder.DropTable(
                name: "release_contents");

            migrationBuilder.RenameColumn(
                name: "release_content_id",
                table: "release_content_items",
                newName: "release_id");

            migrationBuilder.RenameIndex(
                name: "ix_release_content_items_release_content_id",
                table: "release_content_items",
                newName: "ix_release_content_items_release_id");

            migrationBuilder.AddColumn<string>(
                name: "content_error",
                table: "releases",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "content_generated_at",
                table: "releases",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "content_status",
                table: "releases",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_releases_content_status",
                table: "releases",
                column: "content_status");

            migrationBuilder.AddForeignKey(
                name: "fk_release_content_items_releases_release_id",
                table: "release_content_items",
                column: "release_id",
                principalTable: "releases",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_release_content_items_releases_release_id",
                table: "release_content_items");

            migrationBuilder.DropIndex(
                name: "ix_releases_content_status",
                table: "releases");

            migrationBuilder.DropColumn(
                name: "content_error",
                table: "releases");

            migrationBuilder.DropColumn(
                name: "content_generated_at",
                table: "releases");

            migrationBuilder.DropColumn(
                name: "content_status",
                table: "releases");

            migrationBuilder.RenameColumn(
                name: "release_id",
                table: "release_content_items",
                newName: "release_content_id");

            migrationBuilder.RenameIndex(
                name: "ix_release_content_items_release_id",
                table: "release_content_items",
                newName: "ix_release_content_items_release_content_id");

            migrationBuilder.CreateTable(
                name: "release_contents",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    release_id = table.Column<int>(type: "integer", nullable: false),
                    commit_count = table.Column<int>(type: "integer", nullable: false),
                    error_message = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    generated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    provider = table.Column<int>(type: "integer", nullable: true),
                    requested_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_release_contents", x => x.id);
                    table.ForeignKey(
                        name: "fk_release_contents_releases_release_id",
                        column: x => x.release_id,
                        principalTable: "releases",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_release_contents_release_id",
                table: "release_contents",
                column: "release_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_release_contents_status_requested_at",
                table: "release_contents",
                columns: new[] { "status", "requested_at" });

            migrationBuilder.AddForeignKey(
                name: "fk_release_content_items_release_contents_release_content_id",
                table: "release_content_items",
                column: "release_content_id",
                principalTable: "release_contents",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}

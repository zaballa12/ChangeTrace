using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ChangeTrace.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseContent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "release_contents",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    release_id = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    error_message = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    commit_count = table.Column<int>(type: "integer", nullable: false),
                    provider = table.Column<int>(type: "integer", nullable: true),
                    model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    requested_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    generated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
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

            migrationBuilder.CreateTable(
                name: "release_content_items",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    release_content_id = table.Column<int>(type: "integer", nullable: false),
                    section = table.Column<int>(type: "integer", nullable: false),
                    audience = table.Column<int>(type: "integer", nullable: false),
                    module = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    title = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    customer_text = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    technical_text = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    is_highlight = table.Column<bool>(type: "boolean", nullable: false),
                    position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_release_content_items", x => x.id);
                    table.ForeignKey(
                        name: "fk_release_content_items_release_contents_release_content_id",
                        column: x => x.release_content_id,
                        principalTable: "release_contents",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "release_content_item_commits",
                columns: table => new
                {
                    release_content_item_id = table.Column<int>(type: "integer", nullable: false),
                    commit_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_release_content_item_commits", x => new { x.release_content_item_id, x.commit_id });
                    table.ForeignKey(
                        name: "fk_release_content_item_commits_commits_commit_id",
                        column: x => x.commit_id,
                        principalTable: "commits",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_release_content_item_commits_release_content_items_release_",
                        column: x => x.release_content_item_id,
                        principalTable: "release_content_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_release_content_item_commits_commit_id",
                table: "release_content_item_commits",
                column: "commit_id");

            migrationBuilder.CreateIndex(
                name: "ix_release_content_items_release_content_id",
                table: "release_content_items",
                column: "release_content_id");

            migrationBuilder.CreateIndex(
                name: "ix_release_contents_release_id",
                table: "release_contents",
                column: "release_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_release_contents_status_requested_at",
                table: "release_contents",
                columns: new[] { "status", "requested_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "release_content_item_commits");

            migrationBuilder.DropTable(
                name: "release_content_items");

            migrationBuilder.DropTable(
                name: "release_contents");
        }
    }
}

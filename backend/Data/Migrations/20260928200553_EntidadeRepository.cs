using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AgenteDocumentacao.Data.Migrations
{
    /// <inheritdoc />
    public partial class EntidadeRepository : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Commits_PushEvents_PushEventId",
                table: "Commits");

            migrationBuilder.DropIndex(
                name: "IX_PushEvents_RepositoryFullName",
                table: "PushEvents");

            migrationBuilder.DropIndex(
                name: "IX_Commits_CommitSha",
                table: "Commits");

            migrationBuilder.DropColumn(
                name: "GitHubBranch",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "GitHubOwner",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "GitHubRepo",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "RepositoryFullName",
                table: "PushEvents");

            migrationBuilder.DropColumn(
                name: "RepositoryName",
                table: "PushEvents");

            migrationBuilder.AlterColumn<int>(
                name: "RepositoryId",
                table: "PushEvents",
                type: "integer",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AddColumn<int>(
                name: "RepositoryId",
                table: "Commits",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "Repositories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    GitHubRepositoryId = table.Column<long>(type: "bigint", nullable: false),
                    Owner = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    FullName = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    Branch = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Repositories", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "Repositories",
                columns: new[] { "Id", "Branch", "CreatedAt", "FullName", "GitHubRepositoryId", "IsActive", "Name", "Owner" },
                values: new object[] { 1, "main", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "zaballa12/FileOrganizer", 1054569213L, true, "FileOrganizer", "zaballa12" });

            migrationBuilder.CreateIndex(
                name: "IX_PushEvents_RepositoryId",
                table: "PushEvents",
                column: "RepositoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Commits_RepositoryId_CommitSha",
                table: "Commits",
                columns: new[] { "RepositoryId", "CommitSha" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Repositories_GitHubRepositoryId",
                table: "Repositories",
                column: "GitHubRepositoryId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Commits_PushEvents_PushEventId",
                table: "Commits",
                column: "PushEventId",
                principalTable: "PushEvents",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Commits_Repositories_RepositoryId",
                table: "Commits",
                column: "RepositoryId",
                principalTable: "Repositories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_PushEvents_Repositories_RepositoryId",
                table: "PushEvents",
                column: "RepositoryId",
                principalTable: "Repositories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Commits_PushEvents_PushEventId",
                table: "Commits");

            migrationBuilder.DropForeignKey(
                name: "FK_Commits_Repositories_RepositoryId",
                table: "Commits");

            migrationBuilder.DropForeignKey(
                name: "FK_PushEvents_Repositories_RepositoryId",
                table: "PushEvents");

            migrationBuilder.DropTable(
                name: "Repositories");

            migrationBuilder.DropIndex(
                name: "IX_PushEvents_RepositoryId",
                table: "PushEvents");

            migrationBuilder.DropIndex(
                name: "IX_Commits_RepositoryId_CommitSha",
                table: "Commits");

            migrationBuilder.DropColumn(
                name: "RepositoryId",
                table: "Commits");

            migrationBuilder.AddColumn<string>(
                name: "GitHubBranch",
                table: "Settings",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "GitHubOwner",
                table: "Settings",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "GitHubRepo",
                table: "Settings",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<long>(
                name: "RepositoryId",
                table: "PushEvents",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<string>(
                name: "RepositoryFullName",
                table: "PushEvents",
                type: "character varying(400)",
                maxLength: 400,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "RepositoryName",
                table: "PushEvents",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.UpdateData(
                table: "Settings",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "GitHubBranch", "GitHubOwner", "GitHubRepo" },
                values: new object[] { "main", "zaballa12", "FileOrganizer" });

            migrationBuilder.CreateIndex(
                name: "IX_PushEvents_RepositoryFullName",
                table: "PushEvents",
                column: "RepositoryFullName");

            migrationBuilder.CreateIndex(
                name: "IX_Commits_CommitSha",
                table: "Commits",
                column: "CommitSha",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Commits_PushEvents_PushEventId",
                table: "Commits",
                column: "PushEventId",
                principalTable: "PushEvents",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}

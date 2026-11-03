using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChangeTrace.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class CommitAnalysisTopics : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "adds_dependency",
                table: "commit_analyses",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<List<string>>(
                name: "attention_points",
                table: "commit_analyses",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'");

            migrationBuilder.AddColumn<bool>(
                name: "changes_api",
                table: "commit_analyses",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "changes_config",
                table: "commit_analyses",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "changes_database",
                table: "commit_analyses",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "has_tests",
                table: "commit_analyses",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "review_effort",
                table: "commit_analyses",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<List<string>>(
                name: "user_changes",
                table: "commit_analyses",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "adds_dependency",
                table: "commit_analyses");

            migrationBuilder.DropColumn(
                name: "attention_points",
                table: "commit_analyses");

            migrationBuilder.DropColumn(
                name: "changes_api",
                table: "commit_analyses");

            migrationBuilder.DropColumn(
                name: "changes_config",
                table: "commit_analyses");

            migrationBuilder.DropColumn(
                name: "changes_database",
                table: "commit_analyses");

            migrationBuilder.DropColumn(
                name: "has_tests",
                table: "commit_analyses");

            migrationBuilder.DropColumn(
                name: "review_effort",
                table: "commit_analyses");

            migrationBuilder.DropColumn(
                name: "user_changes",
                table: "commit_analyses");
        }
    }
}

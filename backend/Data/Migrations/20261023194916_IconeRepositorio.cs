using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChangeTrace.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class IconeRepositorio : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "IconContent",
                table: "Repositories",
                type: "bytea",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IconContentType",
                table: "Repositories",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "IconUpdatedAt",
                table: "Repositories",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Repositories",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "IconContent", "IconContentType", "IconUpdatedAt" },
                values: new object[] { null, null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IconContent",
                table: "Repositories");

            migrationBuilder.DropColumn(
                name: "IconContentType",
                table: "Repositories");

            migrationBuilder.DropColumn(
                name: "IconUpdatedAt",
                table: "Repositories");
        }
    }
}

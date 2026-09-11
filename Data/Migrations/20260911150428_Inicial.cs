using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgenteDocumentacao.Data.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PushEvents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RepositoryId = table.Column<long>(type: "INTEGER", nullable: false),
                    RepositoryName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    RepositoryFullName = table.Column<string>(type: "TEXT", maxLength: 400, nullable: false),
                    Ref = table.Column<string>(type: "TEXT", maxLength: 400, nullable: false),
                    BeforeSha = table.Column<string>(type: "TEXT", maxLength: 40, nullable: true),
                    AfterSha = table.Column<string>(type: "TEXT", maxLength: 40, nullable: true),
                    PusherName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    SenderLogin = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    IsCreated = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsForced = table.Column<bool>(type: "INTEGER", nullable: false),
                    CompareUrl = table.Column<string>(type: "TEXT", nullable: true),
                    ReceivedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PushEvents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CommitQueue",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PushEventId = table.Column<int>(type: "INTEGER", nullable: false),
                    CommitSha = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    Message = table.Column<string>(type: "TEXT", nullable: false),
                    AuthorName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    AuthorEmail = table.Column<string>(type: "TEXT", maxLength: 320, nullable: true),
                    CommitTimestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CommitUrl = table.Column<string>(type: "TEXT", nullable: true),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ProcessedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ErrorMessage = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommitQueue", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CommitQueue_PushEvents_PushEventId",
                        column: x => x.PushEventId,
                        principalTable: "PushEvents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CommitQueue_PushEventId_CommitSha",
                table: "CommitQueue",
                columns: new[] { "PushEventId", "CommitSha" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CommitQueue_Status_CreatedAt",
                table: "CommitQueue",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PushEvents_ReceivedAt",
                table: "PushEvents",
                column: "ReceivedAt");

            migrationBuilder.CreateIndex(
                name: "IX_PushEvents_RepositoryFullName",
                table: "PushEvents",
                column: "RepositoryFullName");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CommitQueue");

            migrationBuilder.DropTable(
                name: "PushEvents");
        }
    }
}

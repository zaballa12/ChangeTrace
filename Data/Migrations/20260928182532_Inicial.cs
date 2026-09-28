using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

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
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RepositoryId = table.Column<long>(type: "bigint", nullable: false),
                    RepositoryName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    RepositoryFullName = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    Ref = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    BeforeSha = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    AfterSha = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    PusherName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    SenderLogin = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    IsCreated = table.Column<bool>(type: "boolean", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    IsForced = table.Column<bool>(type: "boolean", nullable: false),
                    CompareUrl = table.Column<string>(type: "text", nullable: true),
                    ReceivedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PushEvents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Commits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PushEventId = table.Column<int>(type: "integer", nullable: false),
                    CommitSha = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Message = table.Column<string>(type: "text", nullable: false),
                    AuthorName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    AuthorEmail = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: true),
                    CommitTimestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CommitUrl = table.Column<string>(type: "text", nullable: true),
                    Additions = table.Column<int>(type: "integer", nullable: false),
                    Deletions = table.Column<int>(type: "integer", nullable: false),
                    ChangedFilesCount = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ProcessedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ErrorMessage = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Commits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Commits_PushEvents_PushEventId",
                        column: x => x.PushEventId,
                        principalTable: "PushEvents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CommitAnalyses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CommitId = table.Column<int>(type: "integer", nullable: false),
                    Summary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    ChangeType = table.Column<int>(type: "integer", nullable: false),
                    Criticality = table.Column<int>(type: "integer", nullable: false),
                    FunctionalImpact = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    TechnicalImpact = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    IsBreakingChange = table.Column<bool>(type: "boolean", nullable: false),
                    Confidence = table.Column<decimal>(type: "numeric(3,2)", precision: 3, scale: 2, nullable: false),
                    Provider = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    AnalyzedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommitAnalyses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CommitAnalyses_Commits_CommitId",
                        column: x => x.CommitId,
                        principalTable: "Commits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CommitAnnotations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CommitId = table.Column<int>(type: "integer", nullable: false),
                    Content = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Author = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommitAnnotations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CommitAnnotations_Commits_CommitId",
                        column: x => x.CommitId,
                        principalTable: "Commits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CommitFiles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CommitId = table.Column<int>(type: "integer", nullable: false),
                    FileName = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Additions = table.Column<int>(type: "integer", nullable: false),
                    Deletions = table.Column<int>(type: "integer", nullable: false),
                    Changes = table.Column<int>(type: "integer", nullable: false),
                    PreviousFileName = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommitFiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CommitFiles_Commits_CommitId",
                        column: x => x.CommitId,
                        principalTable: "Commits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CommitModules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CommitAnalysisId = table.Column<int>(type: "integer", nullable: false),
                    ModuleName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommitModules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CommitModules_CommitAnalyses_CommitAnalysisId",
                        column: x => x.CommitAnalysisId,
                        principalTable: "CommitAnalyses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CommitAnalyses_ChangeType",
                table: "CommitAnalyses",
                column: "ChangeType");

            migrationBuilder.CreateIndex(
                name: "IX_CommitAnalyses_CommitId",
                table: "CommitAnalyses",
                column: "CommitId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CommitAnalyses_Criticality",
                table: "CommitAnalyses",
                column: "Criticality");

            migrationBuilder.CreateIndex(
                name: "IX_CommitAnalyses_IsBreakingChange",
                table: "CommitAnalyses",
                column: "IsBreakingChange");

            migrationBuilder.CreateIndex(
                name: "IX_CommitAnnotations_CommitId",
                table: "CommitAnnotations",
                column: "CommitId");

            migrationBuilder.CreateIndex(
                name: "IX_CommitFiles_CommitId",
                table: "CommitFiles",
                column: "CommitId");

            migrationBuilder.CreateIndex(
                name: "IX_CommitFiles_FileName",
                table: "CommitFiles",
                column: "FileName");

            migrationBuilder.CreateIndex(
                name: "IX_CommitModules_CommitAnalysisId",
                table: "CommitModules",
                column: "CommitAnalysisId");

            migrationBuilder.CreateIndex(
                name: "IX_CommitModules_ModuleName",
                table: "CommitModules",
                column: "ModuleName");

            migrationBuilder.CreateIndex(
                name: "IX_Commits_AuthorName",
                table: "Commits",
                column: "AuthorName");

            migrationBuilder.CreateIndex(
                name: "IX_Commits_CommitSha",
                table: "Commits",
                column: "CommitSha",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Commits_CommitTimestamp",
                table: "Commits",
                column: "CommitTimestamp");

            migrationBuilder.CreateIndex(
                name: "IX_Commits_PushEventId",
                table: "Commits",
                column: "PushEventId");

            migrationBuilder.CreateIndex(
                name: "IX_Commits_Status_CreatedAt",
                table: "Commits",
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
                name: "CommitAnnotations");

            migrationBuilder.DropTable(
                name: "CommitFiles");

            migrationBuilder.DropTable(
                name: "CommitModules");

            migrationBuilder.DropTable(
                name: "CommitAnalyses");

            migrationBuilder.DropTable(
                name: "Commits");

            migrationBuilder.DropTable(
                name: "PushEvents");
        }
    }
}

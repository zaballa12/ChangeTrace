using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgenteDocumentacao.Data.Migrations
{
    /// <inheritdoc />
    public partial class IndiceUnicoCommitSha : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CommitQueue_PushEventId_CommitSha",
                table: "CommitQueue");

            migrationBuilder.CreateIndex(
                name: "IX_CommitQueue_CommitSha",
                table: "CommitQueue",
                column: "CommitSha",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CommitQueue_PushEventId",
                table: "CommitQueue",
                column: "PushEventId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CommitQueue_CommitSha",
                table: "CommitQueue");

            migrationBuilder.DropIndex(
                name: "IX_CommitQueue_PushEventId",
                table: "CommitQueue");

            migrationBuilder.CreateIndex(
                name: "IX_CommitQueue_PushEventId_CommitSha",
                table: "CommitQueue",
                columns: new[] { "PushEventId", "CommitSha" },
                unique: true);
        }
    }
}
